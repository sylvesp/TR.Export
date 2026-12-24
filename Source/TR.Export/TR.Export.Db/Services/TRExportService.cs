using Autodesk.AutoCAD.DatabaseServices;
using TR.Export.ArcGis;
using TR.Export.ArcGis.Contracts;
using TR.Export.ArcGis.Models;
using TR.Export.Db.Contracts;
using TR.Export.Db.Services.CoordinateSystems;

namespace TR.Export.Db.Services;

/// <summary>
/// Synchronizes the drawing's entities with the feature layer. Transient: it holds a typed HttpClient
/// (through <see cref="IFeatureSyncService"/>), so resolve it per command.
/// </summary>
internal sealed class TRExportService(
    IExportEntityFilter entityFilter,
    IEntityFeatureFactory featureFactory,
    IFeatureSyncService syncService) : ITRExportService
{
    /// <summary>The drawing name is sent as the features' origin, so an unsaved drawing cannot be exported.</summary>
    private static readonly ExportResult DrawingNotSaved =
        ExportResult.Fail("The drawing has not been saved. Save it before exporting.");

    public ExportResult Execute(IReadOnlyList<Entity> entities, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entities);
        if (entities.Count == 0)
        {
            return ExportResult.Ok("Nothing to synchronize.");
        }

        var database = entities[0].Database;
        if (!DrawingFile.IsSaved(database))
        {
            return DrawingNotSaved;
        }

        var allowed = entities.Where(entity => entityFilter.IsAllowed(entity.ObjectId)).ToList();
        var result = Synchronize(database, allowed, deleteMissing: false, cancellationToken);

        return WithSkippedCount(result, entities.Count - allowed.Count);
    }

    public ExportResult ExecuteAll(Database database, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(database);
        if (!DrawingFile.IsSaved(database))
        {
            return DrawingNotSaved;
        }

        using var transaction = database.TransactionManager.StartTransaction();
        var modelSpaceIds = ReadModelSpaceIds(database, transaction);
        var allowed = modelSpaceIds
            .Where(entityFilter.IsAllowed)
            .Select(id => (Entity)transaction.GetObject(id, OpenMode.ForRead))
            .ToList();

        var result = Synchronize(database, allowed, deleteMissing: true, cancellationToken);
        if (result.Status == ExportStatus.Ok)
        {
            transaction.Commit();
        }

        return WithSkippedCount(result, modelSpaceIds.Count - allowed.Count);
    }

    public ExportResult DeleteAll(Database database, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(database);
        if (!DrawingFile.IsSaved(database))
        {
            return DrawingNotSaved;
        }

        // No features and DeleteMissing: every record of this drawing (origin) is deleted, in every configured layer.
        var request = new SyncRequest(DrawingFile.Name(database), [], DeleteMissing: true);
        return Guarded(() => SyncResultMapper.ToExportResult(Send(request, cancellationToken), []));
    }

    private static List<ObjectId> ReadModelSpaceIds(Database database, Transaction transaction)
    {
        var modelSpaceId = SymbolUtilityServices.GetBlockModelSpaceId(database);
        var modelSpace = (BlockTableRecord)transaction.GetObject(modelSpaceId, OpenMode.ForRead);
        return [.. modelSpace.Cast<ObjectId>()];
    }

    /// <summary>
    /// Builds the features and synchronizes them. An entity whose feature cannot be built is reported as failed, its
    /// record kept, and the others are still synchronized.
    /// </summary>
    /// <param name="entities">Allowed entities only.</param>
    /// <param name="deleteMissing">True for All: records of entities no longer in the drawing are deleted.</param>
    private ExportResult Synchronize(
        Database database, IReadOnlyList<Entity> entities, bool deleteMissing, CancellationToken cancellationToken) =>
        Guarded(() => BuildAndSend(database, entities, deleteMissing, cancellationToken));

    private ExportResult BuildAndSend(
        Database database, IReadOnlyList<Entity> entities, bool deleteMissing, CancellationToken cancellationToken)
    {
        var build = CreateFeatures(database, entities, cancellationToken);
        var request = new SyncRequest(DrawingFile.Name(database), build.Features, deleteMissing) { KeepUids = build.FailedUids };
        return SyncResultMapper.ToExportResult(Send(request, cancellationToken), build.Failures);
    }

    /// <summary>
    /// Blocking on the task is safe on AutoCAD's main thread: the ArcGIS layer never resumes on the calling thread
    /// (ConfigureAwait(false)).
    /// </summary>
    private SyncSummary Send(SyncRequest request, CancellationToken cancellationToken) =>
        syncService.SynchronizeAsync(request, cancellationToken).GetAwaiter().GetResult();

    /// <summary>Runs a synchronization and turns cancellation and expected errors into a result.</summary>
    private static ExportResult Guarded(Func<ExportResult> synchronize)
    {
        try
        {
            return synchronize();
        }
        catch (OperationCanceledException)
        {
            return ExportResult.Cancel("Synchronization cancelled. Batches already sent to the feature service stay applied.");
        }
        catch (HttpRequestException exception)
        {
            return ExportResult.Fail($"The feature service could not be reached or returned an error: {exception.Message}");
        }
        catch (Exception exception) when (IsUserFacing(exception))
        {
            return ExportResult.Fail(exception.Message);
        }
    }

    /// <summary>
    /// Errors whose message is meant for the user: the service rejected a request or the layer is unusable,
    /// the drawing or layer is not set up (no coordinate system, unknown EPSG code), unsupported Civil 3D units,
    /// or an entity type without a geometry converter.
    /// </summary>
    private static bool IsUserFacing(Exception exception) =>
        exception is FeatureServiceException or OriginSafetyException or ExportPreconditionException or NotSupportedException;

    /// <summary>
    /// Builds the features with geometry projected to the layer's spatial reference.
    /// The drawing's coordinate system is checked first, so a drawing without one fails before any request is sent.
    /// </summary>
    private FeatureBuild CreateFeatures(Database database, IReadOnlyList<Entity> entities, CancellationToken cancellationToken)
    {
        var drawingCoordinateSystem = DrawingCoordinateSystem.Code(database);
        var layerSpatialReference = syncService.GetSpatialReferenceAsync(cancellationToken).GetAwaiter().GetResult();

        using var projection = CoordinateProjection.Create(drawingCoordinateSystem, layerSpatialReference);
        var context = new GeometryContext(CurveTolerance.InDrawingUnits(database), projection);

        var build = new FeatureBuild();
        foreach (var entity in entities)
        {
            cancellationToken.ThrowIfCancellationRequested();
            AddFeature(build, entity, context);
        }

        return build;
    }

    /// <summary>
    /// Adds the entity's feature, or records the entity as failed. Any error of one entity (geometry, projection,
    /// AutoCAD) is caught; cancellation and drawing-wide preconditions still stop the run.
    /// </summary>
    private void AddFeature(FeatureBuild build, Entity entity, GeometryContext context)
    {
        try
        {
            build.Features.Add(featureFactory.Create(entity, context));
        }
        catch (Exception exception) when (exception is not (OperationCanceledException or ExportPreconditionException))
        {
            build.AddFailure(entity, exception.Message);
        }
    }

    /// <summary>Appends the number of entities the filter rejected to the result's message and counts.</summary>
    private static ExportResult WithSkippedCount(ExportResult result, int skippedCount) =>
        skippedCount == 0
            ? result
            : result with
            {
                Message = $"{result.Message} {skippedCount} entities skipped (type not exportable).",
                Counts = result.Counts is { } counts ? counts with { Skipped = skippedCount } : null,
            };
}
