using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using TR.Export.ArcGis.Models;
using TR.Export.Db.Contracts;

namespace TR.Export.Db.Services.CoordinateSystems;

/// <summary>
/// Projects with AutoCAD's coordinate system engine (CS-MAP, the one Civil 3D and Map use), headless.
/// X and Y are transformed between the two coordinate systems, datum shift included.
/// Z is only scaled from the source to the target unit; it is not sent through the transformation,
/// so the vertical datum stays as it is.
/// </summary>
internal sealed class CoordinateProjection : ICoordinateProjection, IDisposable
{
    private readonly GeoCoordinateTransformer _transformer;
    private readonly double _zScale;

    private CoordinateProjection(GeoCoordinateTransformer transformer, double zScale, SpatialReference target)
    {
        _transformer = transformer;
        _zScale = zScale;
        Target = target;
    }

    public SpatialReference Target { get; }

    /// <param name="sourceId">The drawing's coordinate system id (see <see cref="DrawingCoordinateSystem"/>).</param>
    /// <param name="target">The layer's spatial reference; its wkid must be an EPSG code AutoCAD knows.</param>
    /// <exception cref="ExportPreconditionException">AutoCAD has no coordinate system for the target's EPSG code.</exception>
    public static CoordinateProjection Create(string sourceId, SpatialReference target)
    {
        var targetId = GeoCoordinateSystemCatalog.FindIdByEpsg(target.Wkid)
            ?? throw new ExportPreconditionException(
                $"AutoCAD has no coordinate system for the layer's spatial reference (EPSG {target.Wkid}).");

        return new CoordinateProjection(GeoCoordinateTransformer.Create(sourceId, targetId), ZScale(sourceId, targetId), target);
    }

    public Coordinate Project(Coordinate coordinate)
    {
        var projected = _transformer.TransformPoint(new Point3d(coordinate.X, coordinate.Y, 0));
        return new Coordinate(projected.X, projected.Y, coordinate.Z * _zScale);
    }

    public void Dispose() => _transformer.Dispose();

    /// <summary>Source units per target unit, from both systems' unit scales (e.g. US survey feet → meters: 0.3048006).</summary>
    private static double ZScale(string sourceId, string targetId)
    {
        using var source = GeoCoordinateSystem.Create(sourceId);
        using var target = GeoCoordinateSystem.Create(targetId);
        return source.UnitScale / target.UnitScale;
    }
}
