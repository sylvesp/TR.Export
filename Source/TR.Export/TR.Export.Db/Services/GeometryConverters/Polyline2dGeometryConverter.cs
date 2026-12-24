using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using TR.Export.Db.Contracts;

namespace TR.Export.Db.Services.GeometryConverters;

/// <summary>
/// 2D (heavy) polyline → ArcGIS polyline, like the lightweight polyline: bulges are densified within
/// <see cref="GeometryContext.ChordTolerance"/>.
/// Curve-fit and spline-fit polylines are exported along their fitted vertices (what AutoCAD displays);
/// spline control vertices are skipped. Needs an open transaction to read the vertices.
/// </summary>
internal sealed class Polyline2dGeometryConverter : IGeometryConverter
{
    public Type EntityType => typeof(Polyline2d);

    public TR.Export.ArcGis.Models.Geometry Convert(Entity entity, GeometryContext context)
    {
        var polyline = (Polyline2d)entity;
        var vertices = polyline.Cast<ObjectId>()
            .Select(OpenVertex)
            .Where(vertex => vertex.VertexType != Vertex2dType.SplineControlVertex)
            .Select(vertex => ToBulgeVertex(vertex, polyline.Elevation))
            .ToList();

        // Vertex positions are in the polyline's object coordinate system (OCS) at its elevation.
        return BulgePath.Build(vertices, polyline.Closed, Matrix3d.PlaneToWorld(polyline.Normal), context.ChordTolerance);
    }

    private static Vertex2d OpenVertex(ObjectId id) => (Vertex2d)id.GetObject(OpenMode.ForRead);

    private static BulgeVertex ToBulgeVertex(Vertex2d vertex, double elevation) =>
        new(new Point3d(vertex.Position.X, vertex.Position.Y, elevation), vertex.Bulge);
}
