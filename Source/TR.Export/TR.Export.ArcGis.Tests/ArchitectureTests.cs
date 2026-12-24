using System.Reflection;

namespace TR.Export.ArcGis.Tests;

/// <summary>Guards the layering rules of TR.Export.ArcGis.</summary>
public class ArchitectureTests
{
    private static readonly string[] AutodeskAssemblyPrefixes =
    [
        "acdbmgd",
        "accoremgd",
        "acmgd",
        "Aec",       // AecBaseMgd, AeccDbMgd, ...
        "Autodesk.",
    ];

    [Fact]
    public void ArcGisAssembly_DoesNotReferenceAutoCadOrCivil3D()
    {
        var assembly = Assembly.Load("TR.Export.ArcGis");

        var autodeskReferences = assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .Where(IsAutodeskAssembly)
            .ToList();

        Assert.Empty(autodeskReferences);
    }

    private static bool IsAutodeskAssembly(string assemblyName) =>
        AutodeskAssemblyPrefixes.Any(prefix => assemblyName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
}
