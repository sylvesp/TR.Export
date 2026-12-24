using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TR.Export.ArcGis.Models;
using TR.Export.ArcGis.Services;
using TR.Export.ArcGis.Tests.TestSupport;

namespace TR.Export.ArcGis.Tests;

public class FeatureServiceClientTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ApplyEditsAsync_SplitsEditsIntoBatchesOfMaxRecordCount()
    {
        var service = new FeatureServiceStub(maxRecordCount: 2);

        var result = await service.Client.ApplyEditsAsync(0, FeatureServiceStub.Adds(5), Ct);

        Assert.Equal([2, 2, 1], service.Handler.ApplyEditsRequests.Select(CountAdds));
        Assert.Equal(5, result.AddResults.Count);
        Assert.True(result.AllSucceeded);
    }

    [Fact]
    public async Task ApplyEditsAsync_UsesDefaultMaxRecordCount_WhenLayerReportsNone()
    {
        var service = new FeatureServiceStub(maxRecordCount: null, defaultMaxRecordCount: 3);

        await service.Client.ApplyEditsAsync(0, FeatureServiceStub.Adds(4), Ct);

        Assert.Equal([3, 1], service.Handler.ApplyEditsRequests.Select(CountAdds));
    }

    [Fact]
    public async Task ApplyEditsAsync_CallsLayerUrls()
    {
        var service = new FeatureServiceStub(maxRecordCount: 10);

        await service.Client.ApplyEditsAsync(3, FeatureServiceStub.Adds(1), Ct);

        Assert.Equal(
            [
                $"GET {FeatureServiceStub.ServiceUrl}/3?f=json",
                $"POST {FeatureServiceStub.ServiceUrl}/3/applyEdits?f=json",
            ],
            service.Handler.Requests.Select(request => $"{request.Method} {request.Uri}"));
    }

    [Fact]
    public async Task ApplyEditsAsync_SendsNoRequests_WhenThereAreNoEdits()
    {
        var service = new FeatureServiceStub(maxRecordCount: 10);

        var result = await service.Client.ApplyEditsAsync(0, new LayerEdits(), Ct);

        Assert.Empty(service.Handler.Requests);
        Assert.Same(ApplyEditsResult.Empty, result);
    }

    [Fact]
    public async Task ApplyEditsAsync_SendsDeletesAsCommaSeparatedIds()
    {
        var service = new FeatureServiceStub(maxRecordCount: 10);

        await service.Client.ApplyEditsAsync(0, new LayerEdits { Deletes = [7, 8, 9] }, Ct);

        var request = Assert.Single(service.Handler.ApplyEditsRequests);
        Assert.Equal("7,8,9", FeatureServiceStub.FormValue(request.Body, "deletes"));
    }

    [Fact]
    public async Task ApplyEditsAsync_ThrowsFeatureServiceException_WhenServiceReturnsError()
    {
        var handler = new StubHttpMessageHandler(_ =>
            """{"error":{"code":498,"message":"Invalid token.","details":["Token expired"]}}""");
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<FeatureServiceException>(
            () => client.ApplyEditsAsync(0, FeatureServiceStub.Adds(1), Ct));

        Assert.Equal(498, exception.Code);
        Assert.Equal(["Token expired"], exception.Details);
    }

    [Fact]
    public async Task ApplyEditsAsync_StopsBeforeNextBatch_WhenCancelled()
    {
        using var cancellation = new CancellationTokenSource();
        var handler = new StubHttpMessageHandler(request =>
        {
            if (request.Method == HttpMethod.Get)
            {
                return """{"maxRecordCount":1}""";
            }

            cancellation.Cancel();
            return """{"addResults":[{"objectId":1,"success":true}]}""";
        });
        var client = CreateClient(handler);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.ApplyEditsAsync(0, FeatureServiceStub.Adds(3), cancellation.Token));

        Assert.Single(handler.ApplyEditsRequests);
    }

    private static int CountAdds(RecordedRequest request) =>
        System.Text.Json.JsonDocument.Parse(FeatureServiceStub.FormValue(request.Body, "adds")!).RootElement.GetArrayLength();

    private static FeatureServiceClient CreateClient(StubHttpMessageHandler handler) => new(
        new HttpClient(handler),
        Options.Create(new FeatureServiceOptions { ServiceUrl = FeatureServiceStub.ServiceUrl }),
        NullLogger<FeatureServiceClient>.Instance);
}
