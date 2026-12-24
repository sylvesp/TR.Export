using Autodesk.AutoCAD.Geometry;
using TR.Export.ArcGis.Models;

namespace TR.Export.Db.Services.GeometryConverters;

/// <summary>A vertex of a polyline-like entity: its point and the bulge of the segment that starts at it.</summary>
internal readonly record struct BulgeVertex(Point3d Point, double Bulge);

/// <summary>
/// Builds one path from vertices with bulges (lightweight and 2D polylines, feature lines).
/// Arc segments are densified within the tolerance; a closed path ends at its first vertex.
/// </summary>
internal static class BulgePath
{
    /// <param name="vertices">Points in the plane's coordinate system; arcs lie in its XY plane.</param>
    /// <param name="toWorld">Maps the plane's coordinates to world coordinates (identity when already world).</param>
    public static PolylineGeometry Build(IReadOnlyList<BulgeVertex> vertices, bool closed, Matrix3d toWorld, double tolerance)
    {
        var path = new PathBuilder();
        if (vertices.Count == 0)
        {
            return path.ToGeometry();
        }

        path.Add(vertices[0].Point.TransformBy(toWorld));
        var segmentCount = closed ? vertices.Count : vertices.Count - 1;
        for (var index = 0; index < segmentCount; index++)
        {
            var end = vertices[(index + 1) % vertices.Count];
            path.AddRange(SegmentPoints(vertices[index], end, tolerance).Select(point => point.TransformBy(toWorld)));
        }

        return path.ToGeometry();
    }

    /// <summary>The arc points (if the segment bulges) followed by the segment's end point.</summary>
    private static IEnumerable<Point3d> SegmentPoints(BulgeVertex start, BulgeVertex end, double tolerance) =>
        ArcDensifier.InteriorPoints(start.Point, end.Point, start.Bulge, tolerance).Append(end.Point);
}
