using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TR.Export.Addin.Contracts;
using TR.Export.Addin.Services;
using TR.Export.ArcGis;
using TR.Export.Db;

namespace TR.Export.Addin;

/// <summary>
/// Composition root: every service the add-in uses is registered here.
/// </summary>
internal static class ServiceRegistration
{
    public static ServiceProvider BuildServiceProvider()
    {
        var settings = AddinSettings.Load();

        var services = new ServiceCollection();
        services.AddSingleton(settings);
        services.AddSingleton<IDrawingSummaryService, DrawingSummaryService>();
        services.AddTRExportDb();
        services.AddTRExportArcGis(options => settings.GetSection(AddinSettings.FeatureServiceSection).Bind(options));

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
    }
}
