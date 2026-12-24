namespace TR.Export.ArcGis.Models;

/// <summary>Applies a coordinate transformation (e.g. a projection) to every vertex of a geometry.</summary>
public static class GeometryTransform
{
    /// <summary>
    /// Returns a copy of <paramref name="geometry"/> with every coordinate transformed and its spatial reference
    /// set to <paramref name="spatialReference"/>.
    /// </summary>
    /// <exception cref="NotSupportedException">The geometry type is unknown.</exception>
    public static Geometry Apply(Geometry geometry, Func<Coordinate, Coordinate> transform, SpatialReference spatialReference)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        ArgumentNullException.ThrowIfNull(transform);

        Geometry transformed = geometry switch
        {
            PointGeometry point => ApplyToPoint(point, transform),
            PolylineGeometry polyline => polyline with { Paths = ApplyToParts(polyline.Paths, transform) },
            PolygonGeometry polygon => polygon with { Rings = ApplyToParts(polygon.Rings, transform) },
            _ => throw new NotSupportedException($"Cannot transform {geometry.GetType().Name}."),
        };

        return transformed with { SpatialReference = spatialReference };
    }

    private static PointGeometry ApplyToPoint(PointGeometry point, Func<Coordinate, Coordinate> transform)
    {
        var coordinate = transform(new Coordinate(point.X, point.Y, point.Z));
        return point with { X = coordinate.X, Y = coordinate.Y, Z = coordinate.Z };
    }

    private static IReadOnlyList<IReadOnlyList<Coordinate>> ApplyToParts(
        IReadOnlyList<IReadOnlyList<Coordinate>> parts, Func<Coordinate, Coordinate> transform) =>
        [.. parts.Select(part => (IReadOnlyList<Coordinate>)[.. part.Select(transform)])];
}
