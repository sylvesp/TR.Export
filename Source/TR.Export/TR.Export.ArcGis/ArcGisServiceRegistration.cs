using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TR.Export.ArcGis.Contracts;
using TR.Export.ArcGis.Services;

namespace TR.Export.ArcGis;

/// <summary>Initialization of the TR.Export.ArcGis layer: registers its services in the host's container.</summary>
public static class ArcGisServiceRegistration
{
    /// <summary>
    /// Registers <see cref="IFeatureServiceClient"/> as a typed HttpClient (IHttpClientFactory) with the token step
    /// in its pipeline, and <see cref="IFeatureSyncService"/> on top of it.
    /// Without an <see cref="IAccessTokenProvider"/> registered beforehand, requests are anonymous.
    /// </summary>
    /// <remarks>
    /// Both services are transient. Resolve them per operation rather than holding them in a singleton,
    /// so IHttpClientFactory can recycle connections.
    /// </remarks>
    public static IServiceCollection AddTRExportArcGis(this IServiceCollection services, Action<FeatureServiceOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.AddOptions<FeatureServiceOptions>()
            .Configure(configure)
            .Validate(o => o.ServiceUrl is { IsAbsoluteUri: true }, "FeatureServiceOptions.ServiceUrl must be an absolute URL.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.LinesLayerName), "FeatureServiceOptions.LinesLayerName must be set.")
            .Validate(o => o.DefaultMaxRecordCount > 0, "FeatureServiceOptions.DefaultMaxRecordCount must be positive.");

        services.AddSingleton<IContentHashService, ContentHashService>();
        services.TryAddSingleton<IAccessTokenProvider, NoAccessTokenProvider>();
        services.AddTransient<AccessTokenHandler>();
        services.AddHttpClient<IFeatureServiceClient, FeatureServiceClient>()
            .AddHttpMessageHandler<AccessTokenHandler>();
        services.AddTransient<IFeatureSyncService, FeatureSyncService>();

        return services;
    }
}
