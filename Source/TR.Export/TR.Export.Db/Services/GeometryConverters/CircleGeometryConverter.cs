using Autodesk.AutoCAD.DatabaseServices;
using TR.Export.Db.Contracts;

namespace TR.Export.Db.Services.GeometryConverters;

/// <summary>
/// Circle → closed ArcGIS polyline (the layer is a line layer), densified within
/// <see cref="GeometryContext.ChordTolerance"/>.
/// </summary>
internal sealed class CircleGeometryConverter : IGeometryConverter
{
    public Type EntityType => typeof(Circle);

    public TR.Export.ArcGis.Models.Geometry Convert(Entity entity, GeometryContext context)
    {
        var circle = (Circle)entity;
        return CircularCurveSampler.Sample(circle, circle.Radius, context.ChordTolerance);
    }
}
