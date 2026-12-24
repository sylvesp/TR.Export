using TR.Export.ArcGis.Contracts;

namespace TR.Export.ArcGis.Services;

/// <summary>Default token provider: anonymous access, no token.</summary>
internal sealed class NoAccessTokenProvider : IAccessTokenProvider
{
    public ValueTask<string?> GetAccessTokenAsync(CancellationToken cancellationToken) => ValueTask.FromResult<string?>(null);
}
