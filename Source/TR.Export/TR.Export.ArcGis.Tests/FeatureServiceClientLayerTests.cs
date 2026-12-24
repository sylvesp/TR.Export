using TR.Export.ArcGis.Services;
using TR.Export.ArcGis.Tests.TestSupport;

namespace TR.Export.ArcGis.Tests;

public class FeatureServiceClientLayerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FindLayerIdAsync_MatchesLayerNameCaseInsensitively()
    {
        var client = CreateClient("""{"layers":[{"id":0,"name":"Points"},{"id":3,"name":"CadEntities"}]}""");

        Assert.Equal(3, await client.FindLayerIdAsync("cadentities", Ct));
    }

    [Fact]
    public async Task FindLayerIdsAsync_FindsSeveralLayersWithOneRequest()
    {
        var handler = new StubHttpMessageHandler(_ => """{"layers":[{"id":0,"name":"Design Points"},{"id":1,"name":"Design Lines"}]}""");
        var client = CreateClient(handler);

        var ids = await client.FindLayerIdsAsync(["Design Points", "design lines"], Ct);

        Assert.Equal((0, 1, 1), (ids["Design Points"], ids["Design Lines"], handler.Requests.Count));
    }

    [Fact]
    public async Task FindLayerIdAsync_Throws_WhenLayerIsMissing()
    {
        var client = CreateClient("""{"layers":[{"id":0,"name":"Points"}]}""");

        await Assert.ThrowsAsync<FeatureServiceException>(() => client.FindLayerIdAsync("CadEntities", Ct));
    }

    [Fact]
    public async Task GetLayerInfoAsync_FallsBackToDefaults_WhenLayerReportsNothing()
    {
        var client = CreateClient("{}");

        var layer = await client.GetLayerInfoAsync(0, Ct);

        Assert.Equal((1000, "OBJECTID"), (layer.MaxRecordCount, layer.ObjectIdField));
    }

    [Fact]
    public async Task GetLayerInfoAsync_PrefersLatestWkid()
    {
        var client = CreateClient("""{"extent":{"spatialReference":{"wkid":102100,"latestWkid":3857}}}""");

        var layer = await client.GetLayerInfoAsync(0, Ct);

        Assert.Equal(new Models.SpatialReference(3857), layer.SpatialReference);
    }

    [Fact]
    public async Task GetLayerInfoAsync_UsesWkid_WhenNoLatestWkid()
    {
        var client = CreateClient("""{"extent":{"spatialReference":{"wkid":2056}}}""");

        var layer = await client.GetLayerInfoAsync(0, Ct);

        Assert.Equal(new Models.SpatialReference(2056), layer.SpatialReference);
    }

    [Fact]
    public async Task GetLayerInfoAsync_ReturnsNoSpatialReference_WhenLayerReportsNone()
    {
        var client = CreateClient("{}");

        var layer = await client.GetLayerInfoAsync(0, Ct);

        Assert.Null(layer.SpatialReference);
    }

    private static FeatureServiceClient CreateClient(string response) =>
        CreateClient(new StubHttpMessageHandler(_ => response));

    private static FeatureServiceClient CreateClient(StubHttpMessageHandler handler) => new(
        new HttpClient(handler),
        Microsoft.Extensions.Options.Options.Create(new FeatureServiceOptions { ServiceUrl = FeatureServiceStub.ServiceUrl }),
        Microsoft.Extensions.Logging.Abstractions.NullLogger<FeatureServiceClient>.Instance);
}
