using Autodesk.AutoCAD.Geometry;
using TR.Export.ArcGis.Models;

namespace TR.Export.Db.Services.GeometryConverters;

/// <summary>Collects world points into one ArcGIS polyline path, skipping consecutive duplicates.</summary>
internal sealed class PathBuilder
{
    private readonly List<Coordinate> _path = [];

    public void Add(Point3d point)
    {
        var coordinate = new Coordinate(point.X, point.Y, point.Z);
        if (_path.Count == 0 || _path[^1] != coordinate)
        {
            _path.Add(coordinate);
        }
    }

    public void AddRange(IEnumerable<Point3d> points)
    {
        foreach (var point in points)
        {
            Add(point);
        }
    }

    public PolylineGeometry ToGeometry() => new([_path]);
}
