using TR.Export.ArcGis.Contracts;

namespace TR.Export.ArcGis.Services;

/// <summary>
/// HttpClient pipeline step that adds the ArcGIS token header when <see cref="IAccessTokenProvider"/> returns a token.
/// ArcGIS Online and ArcGIS Enterprise accept <c>X-Esri-Authorization: Bearer {token}</c>, which keeps the token out of URLs.
/// </summary>
internal sealed class AccessTokenHandler(IAccessTokenProvider tokenProvider) : DelegatingHandler
{
    internal const string HeaderName = "X-Esri-Authorization";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await tokenProvider.GetAccessTokenAsync(cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Remove(HeaderName);
            request.Headers.TryAddWithoutValidation(HeaderName, $"Bearer {token}");
        }

        return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }
}
