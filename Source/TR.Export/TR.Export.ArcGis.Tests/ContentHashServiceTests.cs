using TR.Export.ArcGis.Models;
using TR.Export.ArcGis.Services;
using TR.Export.ArcGis.Tests.TestSupport;

namespace TR.Export.ArcGis.Tests;

public class ContentHashServiceTests
{
    private static readonly ContentHashService Service = new();

    private static EntityFeature Feature(params Coordinate[] path) =>
        TestFeatures.Create(Guid.Parse("11111111-2222-3333-4444-555555555555")) with
        {
            Geometry = new PolylineGeometry([path]) { SpatialReference = new SpatialReference(2056) },
        };

    private static readonly EntityFeature Baseline = Feature(new Coordinate(1, 2, 3), new Coordinate(4, 5, 6));

    [Fact]
    public void ComputeHash_Returns32LowercaseHexCharacters()
    {
        var hash = Service.ComputeHash(Baseline);

        Assert.Matches("^[0-9a-f]{32}$", hash);
    }

    [Fact]
    public void ComputeHash_IsEqual_ForEqualContent()
    {
        var copy = Feature(new Coordinate(1, 2, 3), new Coordinate(4, 5, 6));

        Assert.Equal(Service.ComputeHash(Baseline), Service.ComputeHash(copy));
    }

    [Fact]
    public void ComputeHash_IgnoresTheCurrentContentHash()
    {
        var withOtherHash = Baseline with { ContentHash = "something else" };

        Assert.Equal(Service.ComputeHash(Baseline), Service.ComputeHash(withOtherHash));
    }

    [Fact]
    public void ComputeHash_Changes_WhenAnAttributeChanges()
    {
        var onOtherLayer = Baseline with { Level = "Roads" };

        Assert.NotEqual(Service.ComputeHash(Baseline), Service.ComputeHash(onOtherLayer));
    }

    [Fact]
    public void ComputeHash_Changes_WhenAVertexMoves()
    {
        var moved = Feature(new Coordinate(1, 2, 3), new Coordinate(4, 5.001, 6));

        Assert.NotEqual(Service.ComputeHash(Baseline), Service.ComputeHash(moved));
    }

    [Fact]
    public void ComputeHash_IgnoresDifferencesBelowTheRounding()
    {
        var noisy = Feature(new Coordinate(1.000001, 2, 3), new Coordinate(4, 4.999999, 6));

        Assert.Equal(Service.ComputeHash(Baseline), Service.ComputeHash(noisy));
    }

    [Fact]
    public void ComputeHash_TreatsNegativeZeroAsZero()
    {
        var positive = Feature(new Coordinate(0.00001, 0, 0));
        var negative = Feature(new Coordinate(-0.00001, 0, 0));

        Assert.Equal(Service.ComputeHash(positive), Service.ComputeHash(negative));
    }

    [Fact]
    public void ComputeHash_Changes_WhenTheSpatialReferenceChanges()
    {
        var otherReference = Baseline with
        {
            Geometry = Baseline.Geometry! with { SpatialReference = new SpatialReference(3857) },
        };

        Assert.NotEqual(Service.ComputeHash(Baseline), Service.ComputeHash(otherReference));
    }

    [Fact]
    public void ComputeHash_Works_WithoutGeometry()
    {
        var withoutGeometry = Baseline with { Geometry = null };

        Assert.NotEqual(Service.ComputeHash(Baseline), Service.ComputeHash(withoutGeometry));
    }
}
