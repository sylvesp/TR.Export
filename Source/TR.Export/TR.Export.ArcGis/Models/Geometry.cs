namespace TR.Export.ArcGis.Models;

/// <summary>
/// Base of the ArcGIS REST JSON geometries. ArcGIS has no type discriminator: a geometry is recognised by its
/// properties (x/y, paths, rings), so geometries are serialized by their runtime type.
/// </summary>
public abstract record Geometry
{
    /// <summary>Optional; when null the service assumes the layer's spatial reference.</summary>
    public SpatialReference? SpatialReference { get; init; }
}

/// <summary>Spatial reference by well-known id, e.g. 2056 for CH1903+ / LV95.</summary>
public sealed record SpatialReference(int Wkid);

/// <summary>A vertex. Serialized as [x, y] or [x, y, z].</summary>
public readonly record struct Coordinate(double X, double Y, double? Z = null);

/// <summary>ArcGIS point: <c>{"x":…,"y":…,"z":…}</c>.</summary>
public sealed record PointGeometry(double X, double Y, double? Z = null) : Geometry;

/// <summary>ArcGIS polyline: <c>{"hasZ":…,"paths":[[[x,y,z],…],…]}</c>.</summary>
public sealed record PolylineGeometry(IReadOnlyList<IReadOnlyList<Coordinate>> Paths) : Geometry
{
    public bool HasZ => CoordinateParts.HaveZ(Paths);
}

/// <summary>ArcGIS polygon: <c>{"hasZ":…,"rings":[[[x,y,z],…],…]}</c>. Rings must be closed.</summary>
public sealed record PolygonGeometry(IReadOnlyList<IReadOnlyList<Coordinate>> Rings) : Geometry
{
    public bool HasZ => CoordinateParts.HaveZ(Rings);
}

internal static class CoordinateParts
{
    public static bool HaveZ(IReadOnlyList<IReadOnlyList<Coordinate>> parts) =>
        parts.Any(part => part.Any(coordinate => coordinate.Z.HasValue));
}
