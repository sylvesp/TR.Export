using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Autodesk.Civil;
using TR.Export.Db.Contracts;
using FeatureLine = Autodesk.Civil.DatabaseServices.FeatureLine;

namespace TR.Export.Db.Services.GeometryConverters;

/// <summary>
/// Civil 3D feature line → ArcGIS polyline through all its points (PI and elevation points, world coordinates).
/// Arc segments are densified within <see cref="GeometryContext.ChordTolerance"/>, with Z graded linearly along
/// the arc. A closed feature line's path ends at its first point.
/// </summary>
internal sealed class FeatureLineGeometryConverter : IGeometryConverter
{
    public Type EntityType => typeof(FeatureLine);

    public TR.Export.ArcGis.Models.Geometry Convert(Entity entity, GeometryContext context)
    {
        var featureLine = (FeatureLine)entity;
        var points = featureLine.GetPoints(FeatureLinePointType.AllPoints);
        var segmentCount = featureLine.Closed ? points.Count : points.Count - 1;

        // GetBulge(i) is the bulge of the segment from point i to point i + 1; the last point of an open line has none.
        var vertices = Enumerable.Range(0, points.Count)
            .Select(index => new BulgeVertex(points[index], index < segmentCount ? featureLine.GetBulge(index) : 0))
            .ToList();

        return BulgePath.Build(vertices, featureLine.Closed, Matrix3d.Identity, context.ChordTolerance);
    }
}
