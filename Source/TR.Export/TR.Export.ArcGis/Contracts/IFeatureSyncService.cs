using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Contracts;

/// <summary>
/// Makes the configured feature layers (lines always; points and polygons when named, see
/// <see cref="FeatureServiceOptions"/>) match a drawing's features. Each feature goes to the layer matching its
/// geometry type.
/// Reads the layers' records for the drawing first (no edits while reading), compares them by uid and content hash,
/// then sends adds, updates and deletes per layer. Only records whose origin is exactly the request's origin are ever
/// updated or deleted (checked on the query, on every row read, and on every edit before sending). Deletes: with <see cref="SyncRequest.DeleteMissing"/> every record
/// without a feature; always the old record of a feature that moved to another layer.
/// </summary>
public interface IFeatureSyncService
{
    /// <summary>The spatial reference shared by the configured layers; geometry must be projected to it before synchronizing.</summary>
    /// <exception cref="HttpRequestException">The service answered with an HTTP error status or could not be reached.</exception>
    /// <exception cref="FeatureServiceException">
    /// A layer was not found or reports no spatial reference, or the layers use different spatial references.
    /// </exception>
    Task<SpatialReference> GetSpatialReferenceAsync(CancellationToken cancellationToken);

    /// <exception cref="HttpRequestException">The service answered with an HTTP error status or could not be reached.</exception>
    /// <exception cref="FeatureServiceException">
    /// The service rejected a request as a whole, a layer was not found, or a feature belongs to a layer that is not
    /// configured.
    /// </exception>
    /// <exception cref="NotSupportedException">A feature has no geometry, so it fits no layer.</exception>
    /// <exception cref="OriginSafetyException">
    /// The origin is empty, a feature has another origin, or an edit would target a record not read for this origin.
    /// Thrown before anything is written.
    /// </exception>
    /// <exception cref="OperationCanceledException">Cancelled. If cancelled while writing, batches already sent stay applied.</exception>
    Task<SyncSummary> SynchronizeAsync(SyncRequest request, CancellationToken cancellationToken);
}
