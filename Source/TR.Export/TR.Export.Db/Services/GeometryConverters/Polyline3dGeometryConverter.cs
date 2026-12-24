using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using TR.Export.Db.Contracts;

namespace TR.Export.Db.Services.GeometryConverters;

/// <summary>
/// 3D polyline → ArcGIS polyline through its vertices (world coordinates). 3D polylines have straight segments only.
/// Spline-fit 3D polylines are exported along their fitted vertices (what AutoCAD displays);
/// control vertices are skipped. A closed polyline's path ends at its first vertex.
/// Needs an open transaction to read the vertices.
/// </summary>
internal sealed class Polyline3dGeometryConverter : IGeometryConverter
{
    public Type EntityType => typeof(Polyline3d);

    public TR.Export.ArcGis.Models.Geometry Convert(Entity entity, GeometryContext context)
    {
        var polyline = (Polyline3d)entity;
        var points = polyline.Cast<ObjectId>()
            .Select(OpenVertex)
            .Where(vertex => vertex.VertexType != Vertex3dType.ControlVertex)
            .Select(vertex => vertex.Position)
            .ToList();

        var path = new PathBuilder();
        path.AddRange(points);
        if (polyline.Closed && points.Count > 0)
        {
            path.Add(points[0]);
        }

        return path.ToGeometry();
    }

    private static PolylineVertex3d OpenVertex(ObjectId id) => (PolylineVertex3d)id.GetObject(OpenMode.ForRead);
}
