using System.Text.Json;
using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Contracts;

/// <summary>
/// Client of an ArcGIS feature service (REST API), configured by <see cref="FeatureServiceOptions"/>.
/// All methods throw <see cref="HttpRequestException"/> when the service answers with an HTTP error status or cannot be
/// reached, <see cref="FeatureServiceException"/> when it rejects a request, and
/// <see cref="OperationCanceledException"/> when cancelled.
/// </summary>
public interface IFeatureServiceClient
{
    /// <summary>Finds the id of the layer with the given name (case-insensitive) in the feature service.</summary>
    /// <exception cref="FeatureServiceException">The service has no layer with that name.</exception>
    Task<int> FindLayerIdAsync(string layerName, CancellationToken cancellationToken);

    /// <summary>Finds the ids of several layers with one request; the result is keyed case-insensitively by name.</summary>
    /// <exception cref="FeatureServiceException">The service has no layer with one of the names.</exception>
    Task<IReadOnlyDictionary<string, int>> FindLayerIdsAsync(
        IReadOnlyCollection<string> layerNames, CancellationToken cancellationToken);

    /// <summary>Reads the layer's maxRecordCount (or the configured default), object id field and spatial reference.</summary>
    Task<LayerInfo> GetLayerInfoAsync(int layerId, CancellationToken cancellationToken);

    /// <summary>
    /// Runs an attribute-only query and reads all pages (resultOffset / resultRecordCount) until the service reports
    /// no more records. Each row maps field name to value.
    /// </summary>
    Task<IReadOnlyList<IReadOnlyDictionary<string, JsonElement>>> QueryAttributesAsync(
        int layerId, AttributeQuery query, CancellationToken cancellationToken);

    /// <summary>
    /// Applies adds, updates and deletes to a layer with the applyEdits operation.
    /// The edits are sent in batches no larger than the layer's maxRecordCount
    /// (or <see cref="FeatureServiceOptions.DefaultMaxRecordCount"/> when the layer reports none).
    /// Each batch is atomic when <see cref="FeatureServiceOptions.RollbackOnFailure"/> is set; the batches together are not.
    /// </summary>
    /// <param name="layerId">The layer id within the feature service, e.g. 0.</param>
    /// <param name="edits">The edits to apply.</param>
    /// <param name="cancellationToken">Stops the operation; batches already sent stay applied.</param>
    /// <returns>Per-feature results over all batches. Rejected single edits are reported here, not thrown.</returns>
    Task<ApplyEditsResult> ApplyEditsAsync(int layerId, LayerEdits edits, CancellationToken cancellationToken);
}
