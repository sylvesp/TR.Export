using Autodesk.AutoCAD.DatabaseServices;
using TR.Export.Db.Contracts;

namespace TR.Export.Db.Services.GeometryConverters;

/// <summary>Line → ArcGIS polyline with one two-point path (world coordinates with Z).</summary>
internal sealed class LineGeometryConverter : IGeometryConverter
{
    public Type EntityType => typeof(Line);

    public TR.Export.ArcGis.Models.Geometry Convert(Entity entity, GeometryContext context)
    {
        var line = (Line)entity;
        var path = new PathBuilder();
        path.Add(line.StartPoint);
        path.Add(line.EndPoint);
        return path.ToGeometry();
    }
}
