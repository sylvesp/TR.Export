using Autodesk.AutoCAD.DatabaseServices;
using TR.Export.ArcGis.Models;

namespace TR.Export.Db.Services.GeometryConverters;

/// <summary>
/// Densifies arcs and circles at equal angle steps within the tolerance. Their curve parameter is the angle in
/// radians, so the points come from <see cref="Curve.GetPointAtParameter"/> in world coordinates.
/// </summary>
internal static class CircularCurveSampler
{
    public static PolylineGeometry Sample(Curve curve, double radius, double tolerance)
    {
        var includedAngle = curve.EndParam - curve.StartParam;
        var segmentCount = ArcDensifier.SegmentCount(includedAngle, radius, tolerance);

        var path = new PathBuilder();
        for (var index = 0; index < segmentCount; index++)
        {
            path.Add(curve.GetPointAtParameter(curve.StartParam + (includedAngle * index / segmentCount)));
        }

        path.Add(curve.EndPoint); // exact end; for a circle the start point, which closes the path
        return path.ToGeometry();
    }
}
