using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TR.Export.ArcGis.Contracts;
using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Services;

/// <summary>
/// <see cref="IFeatureSyncService"/>: find the three layers → read the origin's records from each (all pages) →
/// compare per layer → apply edits per layer. Nothing is written until every layer has been read.
/// </summary>
internal sealed class FeatureSyncService(
    IFeatureServiceClient client,
    IOptions<FeatureServiceOptions> options,
    ILogger<FeatureSyncService> logger) : IFeatureSyncService
{
    public async Task<SpatialReference> GetSpatialReferenceAsync(CancellationToken cancellationToken)
    {
        var layers = await ResolveLayersAsync(cancellationToken).ConfigureAwait(false);

        var withoutReference = layers.FirstOrDefault(layer => layer.Info.SpatialReference is null);
        if (withoutReference is not null)
        {
            throw new FeatureServiceException($"Layer '{withoutReference.Name}' reports no spatial reference.");
        }

        var references = layers.Select(layer => layer.Info.SpatialReference!).Distinct().ToList(); // none null, see above
        return references.Count == 1
            ? references[0]
            : throw new FeatureServiceException(
                $"The layers use different spatial references ({DescribeReferences(layers)}); they must all use the same one.");
    }

    public async Task<SyncSummary> SynchronizeAsync(SyncRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        OriginGuard.EnsureRequestIsOneOrigin(request);

        var featuresByLayer = request.Features.ToLookup(FeatureLayerKinds.Of);
        EnsureLayersConfigured(featuresByLayer);

        var layers = await ResolveLayersAsync(cancellationToken).ConfigureAwait(false);
        var remoteByLayer = new Dictionary<FeatureLayerKind, IReadOnlyList<RemoteRecord>>();
        foreach (var layer in layers)
        {
            remoteByLayer[layer.Kind] = await ReadRemoteRecordsAsync(layer, request.Origin, cancellationToken).ConfigureAwait(false);
        }

        // Every layer is planned and checked before the first write, so a failed check sends nothing at all.
        var plans = layers.Select(layer => PlanLayer(layer, [.. featuresByLayer[layer.Kind]], remoteByLayer[layer.Kind], request)).ToList();

        var summary = SyncSummary.Empty;
        foreach (var (layer, plan) in layers.Zip(plans))
        {
            summary = summary.Plus(await ApplyAsync(layer, request.Origin, plan, cancellationToken).ConfigureAwait(false));
        }

        return summary;
    }

    /// <summary>The layer's edits; throws if any update or delete targets a record not read for this origin.</summary>
    private static SyncPlan PlanLayer(
        TargetLayer layer, IReadOnlyList<EntityFeature> features, IReadOnlyList<RemoteRecord> ownRecords, SyncRequest request)
    {
        var plan = SyncPlanner.Plan(features, ownRecords, DeletePolicyFor(layer, request), layer.Info.ObjectIdField);
        OriginGuard.EnsureOnlyOwnRecords(plan.Edits, ownRecords, layer.Info.ObjectIdField);
        return plan;
    }

    /// <summary>Fails before any request when a feature belongs to a layer that is not configured (e.g. polygons).</summary>
    private void EnsureLayersConfigured(ILookup<FeatureLayerKind, EntityFeature> featuresByLayer)
    {
        var configured = options.Value.ConfiguredLayers();
        var missing = featuresByLayer.Select(group => group.Key).Where(kind => !configured.Contains(kind)).ToList();
        if (missing.Count > 0)
        {
            throw new FeatureServiceException(
                $"No layer is configured for {string.Join(", ", missing)} features; set its name in the settings.");
        }
    }

    /// <summary>
    /// The configured layers (lines always; points and polygons when named), with their ids (one request) and
    /// descriptions. Layers that are not configured are neither read nor written.
    /// </summary>
    private async Task<List<TargetLayer>> ResolveLayersAsync(CancellationToken cancellationToken)
    {
        var names = options.Value.ConfiguredLayers().ToDictionary(kind => kind, kind => options.Value.LayerName(kind)!);
        var ids = await client.FindLayerIdsAsync(names.Values, cancellationToken).ConfigureAwait(false);

        var layers = new List<TargetLayer>();
        foreach (var (kind, name) in names)
        {
            var info = await client.GetLayerInfoAsync(ids[name], cancellationToken).ConfigureAwait(false);
            layers.Add(new TargetLayer(kind, name, ids[name], info));
        }

        return layers;
    }

    private async Task<IReadOnlyList<RemoteRecord>> ReadRemoteRecordsAsync(
        TargetLayer layer, string origin, CancellationToken cancellationToken)
    {
        var objectIdField = layer.Info.ObjectIdField;
        var query = new AttributeQuery(
            Where: WhereClause.FieldEquals(EntityFeature.Fields.Origin, origin),
            OutFields: [objectIdField, EntityFeature.Fields.Uid, EntityFeature.Fields.ContentHash, EntityFeature.Fields.Origin],
            OrderByField: objectIdField,
            PageSize: layer.Info.MaxRecordCount);

        // The origin is read back and checked exactly: only those records can ever be updated or deleted.
        var rows = await client.QueryAttributesAsync(layer.Id, query, cancellationToken).ConfigureAwait(false);
        return [.. rows.Select(row => RemoteRecordReader.Read(row, objectIdField, origin)).OfType<RemoteRecord>()];
    }

    /// <summary>
    /// Features that now belong to another layer lose their record in this one, also in a selection run.
    /// The request's kept uids are never deleted.
    /// </summary>
    private static DeletePolicy DeletePolicyFor(TargetLayer layer, SyncRequest request) => new(
        request.DeleteMissing,
        request.Features.Where(feature => FeatureLayerKinds.Of(feature) != layer.Kind).Select(feature => feature.Uid).ToHashSet())
    {
        Keep = request.KeepUids,
    };

    private async Task<SyncSummary> ApplyAsync(TargetLayer layer, string origin, SyncPlan plan, CancellationToken cancellationToken)
    {
        var edits = plan.Edits;
        logger.LogInformation(
            "Synchronizing {Origin} with layer {LayerName} ({LayerId}): {Adds} adds, {Updates} updates, {Deletes} deletes, {Unchanged} unchanged.",
            origin, layer.Name, layer.Id, edits.Adds.Count, edits.Updates.Count, edits.Deletes.Count, plan.Unchanged);

        var result = await client.ApplyEditsAsync(layer.Id, edits, cancellationToken).ConfigureAwait(false);
        return new SyncSummary(
            edits.Adds.Count, edits.Updates.Count, plan.Unchanged, edits.Deletes.Count, RejectedEdits.Of(edits, result));
    }

    private static string DescribeReferences(IEnumerable<TargetLayer> layers) =>
        string.Join(", ", layers.Select(layer => $"'{layer.Name}': EPSG {layer.Info.SpatialReference!.Wkid}"));

    private sealed record TargetLayer(FeatureLayerKind Kind, string Name, int Id, LayerInfo Info);
}
