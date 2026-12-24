using Autodesk.AutoCAD.DatabaseServices;
using TR.Export.Db.Contracts;

namespace TR.Export.Db.Services.GeometryConverters;

/// <summary>Spline → ArcGIS polyline, densified adaptively within <see cref="GeometryContext.ChordTolerance"/>.</summary>
internal sealed class SplineGeometryConverter : IGeometryConverter
{
    private const int MinimumSpans = 8;

    public Type EntityType => typeof(Spline);

    public TR.Export.ArcGis.Models.Geometry Convert(Entity entity, GeometryContext context)
    {
        var spline = (Spline)entity;

        // Two spans per control point: a span then covers less than one polynomial piece's worth of bending.
        var initialSpans = Math.Max(MinimumSpans, 2 * spline.NumControlPoints);
        return new AdaptiveCurveSampler(spline, context.ChordTolerance).Sample(initialSpans);
    }
}
