namespace TR.Export.ArcGis.Models;

/// <summary>Turns a closed path into a polygon ring as ArcGIS expects it.</summary>
public static class PolygonRing
{
    /// <summary>
    /// A polygon with one ring: closed (ends at its first point) and clockwise in X/Y, the orientation of an outer ring.
    /// Returns null when the path encloses no area (fewer than 3 distinct points, or all on a line).
    /// </summary>
    public static PolygonGeometry? FromClosedPath(IReadOnlyList<Coordinate> path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var isOpen = path.Count > 0 && path[0] != path[^1];
        List<Coordinate> ring = isOpen ? [.. path, path[0]] : [.. path];
        var area = SignedArea(ring);
        if (ring.Count < 4 || area == 0)
        {
            return null;
        }

        if (area > 0)
        {
            ring.Reverse(); // counter-clockwise → clockwise
        }

        return new PolygonGeometry([ring]);
    }

    /// <summary>Shoelace formula over a closed ring: positive when counter-clockwise.</summary>
    private static double SignedArea(List<Coordinate> ring)
    {
        var twiceArea = 0.0;
        for (var index = 0; index < ring.Count - 1; index++)
        {
            twiceArea += (ring[index].X * ring[index + 1].Y) - (ring[index + 1].X * ring[index].Y);
        }

        return twiceArea / 2;
    }
}
