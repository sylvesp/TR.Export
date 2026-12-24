using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis;

/// <summary>Settings of the feature service client, passed in through <see cref="ArcGisServiceRegistration.AddTRExportArcGis"/>.</summary>
public sealed class FeatureServiceOptions
{
    /// <summary>
    /// The feature service, e.g. <c>https://services.arcgis.com/{org}/arcgis/rest/services/{name}/FeatureServer</c>.
    /// Required; must be an absolute URL.
    /// </summary>
    public Uri? ServiceUrl { get; set; }

    /// <summary>
    /// Name of the layer that receives point features. Optional: when empty the layer is not used, and a point feature
    /// fails the synchronization.
    /// </summary>
    public string? PointsLayerName { get; set; }

    /// <summary>Name of the layer that receives polyline features. Required.</summary>
    public string? LinesLayerName { get; set; }

    /// <summary>
    /// Name of the layer that receives polygon features. Optional: when empty the layer is not used, and a polygon
    /// feature fails the synchronization.
    /// </summary>
    public string? PolygonsLayerName { get; set; }

    /// <summary>Batch size used when the layer does not report a maxRecordCount.</summary>
    public int DefaultMaxRecordCount { get; set; } = 1000;

    /// <summary>
    /// Sent as rollbackOnFailure with every applyEdits request. Applies per batch:
    /// batches that were already applied are not rolled back when a later batch fails.
    /// </summary>
    public bool RollbackOnFailure { get; set; } = true;

    /// <summary>The layer kinds with a configured layer name.</summary>
    public IReadOnlyList<FeatureLayerKind> ConfiguredLayers() =>
        [.. FeatureLayerKinds.All.Where(kind => !string.IsNullOrWhiteSpace(LayerName(kind)))];

    /// <summary>The configured layer name for a kind of feature; null or empty when not configured.</summary>
    public string? LayerName(FeatureLayerKind kind) => kind switch
    {
        FeatureLayerKind.Points => PointsLayerName,
        FeatureLayerKind.Lines => LinesLayerName,
        FeatureLayerKind.Polygons => PolygonsLayerName,
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
}
