namespace TR.Export.ArcGis.Models;

/// <summary>The three target layers of the feature service; a feature goes to the one matching its geometry type.</summary>
public enum FeatureLayerKind
{
    Points,
    Lines,
    Polygons,
}

public static class FeatureLayerKinds
{
    public static IReadOnlyList<FeatureLayerKind> All { get; } = Enum.GetValues<FeatureLayerKind>();

    /// <summary>Point → Points, polyline → Lines, polygon → Polygons.</summary>
    /// <exception cref="NotSupportedException">The feature has no geometry, or one of another type.</exception>
    public static FeatureLayerKind Of(EntityFeature feature)
    {
        ArgumentNullException.ThrowIfNull(feature);

        return feature.Geometry switch
        {
            PointGeometry => FeatureLayerKind.Points,
            PolylineGeometry => FeatureLayerKind.Lines,
            PolygonGeometry => FeatureLayerKind.Polygons,
            null => throw new NotSupportedException($"Entity {feature.Handle:X} has no geometry; it fits no layer."),
            var other => throw new NotSupportedException($"No layer for {other.GetType().Name}."),
        };
    }
}
