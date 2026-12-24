using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Tests;

public class PolygonRingTests
{
    private static readonly Coordinate A = new(0, 0, 5);
    private static readonly Coordinate B = new(10, 0, 5);
    private static readonly Coordinate C = new(10, 10, 5);
    private static readonly Coordinate D = new(0, 10, 5);

    [Fact]
    public void FromClosedPath_KeepsClockwiseRing()
    {
        var polygon = PolygonRing.FromClosedPath([A, D, C, B, A]);

        Assert.Equal([A, D, C, B, A], Assert.Single(polygon!.Rings));
    }

    [Fact]
    public void FromClosedPath_ReversesCounterClockwiseRing()
    {
        var polygon = PolygonRing.FromClosedPath([A, B, C, D, A]);

        Assert.Equal([A, D, C, B, A], Assert.Single(polygon!.Rings));
    }

    [Fact]
    public void FromClosedPath_ClosesOpenRing()
    {
        var polygon = PolygonRing.FromClosedPath([A, D, C, B]);

        Assert.Equal([A, D, C, B, A], Assert.Single(polygon!.Rings));
    }

    [Theory]
    [MemberData(nameof(PathsWithoutArea))]
    public void FromClosedPath_ReturnsNull_WhenPathEnclosesNoArea(Coordinate[] path)
    {
        Assert.Null(PolygonRing.FromClosedPath(path));
    }

    // Rows typed explicitly: an untyped [] would bind to xUnit's TheoryDataRow overload of Add.
    public static TheoryData<Coordinate[]> PathsWithoutArea() => new()
    {
        Array.Empty<Coordinate>(),
        new[] { A, B, A },
        new[] { A, B, new Coordinate(20, 0, 5), A }, // all on one line
    };
}
