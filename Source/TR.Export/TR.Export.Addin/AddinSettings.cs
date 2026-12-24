using Microsoft.Extensions.Configuration;

namespace TR.Export.Addin;

/// <summary>
/// Loads appsettings.json from the add-in's own folder. AppContext.BaseDirectory cannot be used:
/// inside Civil 3D it is the AutoCAD install folder, not the folder the add-in was loaded from.
/// </summary>
internal static class AddinSettings
{
    public const string FileName = "appsettings.json";

    public const string FeatureServiceSection = "FeatureService";

    public static IConfiguration Load() => new ConfigurationBuilder()
        .SetBasePath(AddinDirectory())
        .AddJsonFile(FileName, optional: false, reloadOnChange: false)
        .Build();

    private static string AddinDirectory() =>
        System.IO.Path.GetDirectoryName(typeof(AddinSettings).Assembly.Location)
        ?? throw new InvalidOperationException("The TR.Export.Addin folder could not be determined.");
}
