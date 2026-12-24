using Autodesk.AutoCAD.DatabaseServices;
using TR.Export.Db.Contracts;

namespace TR.Export.Db.Services.GeometryConverters;

/// <summary>Arc → ArcGIS polyline, densified within <see cref="GeometryContext.ChordTolerance"/>.</summary>
internal sealed class ArcGeometryConverter : IGeometryConverter
{
    public Type EntityType => typeof(Arc);

    public TR.Export.ArcGis.Models.Geometry Convert(Entity entity, GeometryContext context)
    {
        var arc = (Arc)entity;
        return CircularCurveSampler.Sample(arc, arc.Radius, context.ChordTolerance);
    }
}
