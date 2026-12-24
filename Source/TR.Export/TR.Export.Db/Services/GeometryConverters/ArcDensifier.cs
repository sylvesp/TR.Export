using Autodesk.AutoCAD.Geometry;

namespace TR.Export.Db.Services.GeometryConverters;

/// <summary>Replaces a bulged (arc) segment by points on the arc.</summary>
internal static class ArcDensifier
{
    /// <summary>
    /// The points strictly between <paramref name="start"/> and <paramref name="end"/> on the arc with the given bulge,
    /// spaced so that no chord deviates from the arc by more than <paramref name="tolerance"/>.
    /// The arc lies in the XY plane; Z changes linearly from start to end (constant grade along the arc).
    /// Returns nothing for a straight segment (bulge 0) or a segment of zero length in XY.
    /// </summary>
    /// <param name="bulge">tan(θ/4) of the included angle θ; positive is counter-clockwise.</param>
    public static IEnumerable<Point3d> InteriorPoints(Point3d start, Point3d end, double bulge, double tolerance)
    {
        var start2d = new Point2d(start.X, start.Y);
        var end2d = new Point2d(end.X, end.Y);
        var chord = start2d.GetDistanceTo(end2d);
        if (bulge == 0 || chord == 0)
        {
            return [];
        }

        var includedAngle = 4 * Math.Atan(bulge);
        var radius = chord * (1 + (bulge * bulge)) / (4 * Math.Abs(bulge));
        var center = Center(start2d, end2d, bulge, chord);
        var segmentCount = SegmentCount(Math.Abs(includedAngle), radius, tolerance);
        var startAngle = Math.Atan2(start.Y - center.Y, start.X - center.X);

        return Enumerable.Range(1, segmentCount - 1).Select(index =>
        {
            var fraction = (double)index / segmentCount;
            return PointOnArc(center, radius, startAngle + (includedAngle * fraction), start.Z + ((end.Z - start.Z) * fraction));
        });
    }

    /// <summary>
    /// Number of chords for an arc so that none deviates more than <paramref name="tolerance"/>:
    /// a chord spanning angle φ deviates r(1 − cos(φ/2)), so φ may be at most 2·acos(1 − tolerance / r).
    /// </summary>
    /// <param name="includedAngle">Absolute included angle in radians.</param>
    public static int SegmentCount(double includedAngle, double radius, double tolerance)
    {
        if (tolerance >= radius)
        {
            return Math.Max(1, (int)Math.Ceiling(includedAngle / Math.PI)); // at most a half circle per chord
        }

        var maxSegmentAngle = 2 * Math.Acos(1 - (tolerance / radius));
        return Math.Max(1, (int)Math.Ceiling(includedAngle / maxSegmentAngle));
    }

    /// <summary>The center lies on the chord's perpendicular bisector, at signed distance c(1 − b²) / 4b to its left.</summary>
    private static Point2d Center(Point2d start, Point2d end, double bulge, double chord)
    {
        var offset = chord * (1 - (bulge * bulge)) / (4 * bulge);
        var leftNormalX = -(end.Y - start.Y) / chord;
        var leftNormalY = (end.X - start.X) / chord;
        return new Point2d(
            ((start.X + end.X) / 2) + (leftNormalX * offset),
            ((start.Y + end.Y) / 2) + (leftNormalY * offset));
    }

    private static Point3d PointOnArc(Point2d center, double radius, double angle, double z) =>
        new(center.X + (radius * Math.Cos(angle)), center.Y + (radius * Math.Sin(angle)), z);
}
