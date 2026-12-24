using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using TR.Export.Db.Contracts;

namespace TR.Export.Db.Services.GeometryConverters;

/// <summary>
/// AutoCAD (lightweight) polyline → ArcGIS polyline with one path, in world coordinates with Z.
/// Arc segments (bulges) are densified within <see cref="GeometryContext.ChordTolerance"/>.
/// A closed polyline's path ends at its first vertex.
/// </summary>
internal sealed class PolylineGeometryConverter : IGeometryConverter
{
    public Type EntityType => typeof(Polyline);

    public TR.Export.ArcGis.Models.Geometry Convert(Entity entity, GeometryContext context)
    {
        var polyline = (Polyline)entity;
        var vertices = Enumerable.Range(0, polyline.NumberOfVertices)
            .Select(index => ToBulgeVertex(polyline, index))
            .ToList();

        // Vertices are in the polyline's object coordinate system (OCS) at its elevation.
        return BulgePath.Build(vertices, polyline.Closed, Matrix3d.PlaneToWorld(polyline.Normal), context.ChordTolerance);
    }

    private static BulgeVertex ToBulgeVertex(Polyline polyline, int index)
    {
        var point = polyline.GetPoint2dAt(index);
        return new BulgeVertex(new Point3d(point.X, point.Y, polyline.Elevation), polyline.GetBulgeAt(index));
    }
}
