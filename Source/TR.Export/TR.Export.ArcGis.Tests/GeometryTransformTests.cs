using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Tests;

public class GeometryTransformTests
{
    private static readonly SpatialReference Target = new(2056);

    private static Coordinate Shift(Coordinate c) => new(c.X + 100, c.Y + 200, c.Z * 2);

    [Fact]
    public void Apply_TransformsEveryPolylineVertex_AndSetsSpatialReference()
    {
        var polyline = new PolylineGeometry([[new Coordinate(1, 2, 3), new Coordinate(4, 5, 6)]]);

        var result = Assert.IsType<PolylineGeometry>(GeometryTransform.Apply(polyline, Shift, Target));

        Assert.Equal([new Coordinate(101, 202, 6), new Coordinate(104, 205, 12)], result.Paths[0]);
        Assert.Equal(Target, result.SpatialReference);
    }

    [Fact]
    public void Apply_TransformsPoint()
    {
        var result = Assert.IsType<PointGeometry>(GeometryTransform.Apply(new PointGeometry(1, 2), Shift, Target));

        Assert.Equal((101d, 202d, (double?)null), (result.X, result.Y, result.Z));
    }

    [Fact]
    public void Apply_TransformsPolygonRings()
    {
        var polygon = new PolygonGeometry([[new Coordinate(0, 0), new Coordinate(1, 0), new Coordinate(0, 0)]]);

        var result = Assert.IsType<PolygonGeometry>(GeometryTransform.Apply(polygon, Shift, Target));

        Assert.Equal([new Coordinate(100, 200), new Coordinate(101, 200), new Coordinate(100, 200)], result.Rings[0]);
    }
}
