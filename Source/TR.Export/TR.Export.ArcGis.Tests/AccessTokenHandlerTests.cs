using TR.Export.ArcGis.Contracts;
using TR.Export.ArcGis.Services;
using TR.Export.ArcGis.Tests.TestSupport;

namespace TR.Export.ArcGis.Tests;

public class AccessTokenHandlerTests
{
    [Fact]
    public async Task SendAsync_AddsEsriAuthorizationHeader_WhenProviderReturnsToken()
    {
        var request = await SendThroughHandler(new FixedTokenProvider("abc123"));

        Assert.Equal(["Bearer abc123"], request.Message.Headers.GetValues(AccessTokenHandler.HeaderName));
    }

    [Fact]
    public async Task SendAsync_SendsNoHeader_WhenProviderReturnsNoToken()
    {
        var request = await SendThroughHandler(new NoAccessTokenProvider());

        Assert.False(request.Message.Headers.Contains(AccessTokenHandler.HeaderName));
    }

    private static async Task<RecordedRequest> SendThroughHandler(IAccessTokenProvider tokenProvider)
    {
        var stub = new StubHttpMessageHandler(_ => "{}");
        using var client = new HttpClient(new AccessTokenHandler(tokenProvider) { InnerHandler = stub });

        using var response = await client.GetAsync(FeatureServiceStub.ServiceUrl, TestContext.Current.CancellationToken);

        return Assert.Single(stub.Requests);
    }

    private sealed class FixedTokenProvider(string token) : IAccessTokenProvider
    {
        public ValueTask<string?> GetAccessTokenAsync(CancellationToken cancellationToken) => ValueTask.FromResult<string?>(token);
    }
}
