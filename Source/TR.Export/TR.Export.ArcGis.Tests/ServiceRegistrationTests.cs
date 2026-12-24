using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TR.Export.ArcGis.Contracts;
using TR.Export.ArcGis.Services;
using TR.Export.ArcGis.Tests.TestSupport;

namespace TR.Export.ArcGis.Tests;

public class ServiceRegistrationTests
{
    [Fact]
    public void AddTRExportArcGis_RegistersServices()
    {
        using var provider = BuildProvider(ValidOptions);

        Assert.IsType<FeatureServiceClient>(provider.GetRequiredService<IFeatureServiceClient>());
        Assert.IsType<FeatureSyncService>(provider.GetRequiredService<IFeatureSyncService>());
        Assert.IsType<NoAccessTokenProvider>(provider.GetRequiredService<IAccessTokenProvider>());
    }

    [Fact]
    public void AddTRExportArcGis_RejectsMissingServiceUrl()
    {
        using var provider = BuildProvider(options => FakeFeatureLayer.ConfigureOptions(options));

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IFeatureServiceClient>());
    }

    [Fact]
    public void AddTRExportArcGis_RejectsMissingLinesLayerName()
    {
        using var provider = BuildProvider(options =>
        {
            ValidOptions(options);
            options.LinesLayerName = " ";
        });

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IFeatureServiceClient>());
    }

    [Fact]
    public void AddTRExportArcGis_AcceptsMissingPointsAndPolygonsLayerNames()
    {
        using var provider = BuildProvider(options =>
        {
            ValidOptions(options);
            (options.PointsLayerName, options.PolygonsLayerName) = ("", null);
        });

        Assert.IsType<FeatureServiceClient>(provider.GetRequiredService<IFeatureServiceClient>());
    }

    private static void ValidOptions(FeatureServiceOptions options)
    {
        options.ServiceUrl = FeatureServiceStub.ServiceUrl;
        FakeFeatureLayer.ConfigureOptions(options);
    }

    private static ServiceProvider BuildProvider(Action<FeatureServiceOptions> configure) =>
        new ServiceCollection().AddTRExportArcGis(configure).BuildServiceProvider();
}
