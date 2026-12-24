using Autodesk.AutoCAD.ApplicationServices.Core;
using Autodesk.AutoCAD.Runtime;
using Microsoft.Extensions.DependencyInjection;

[assembly: ExtensionApplication(typeof(TR.Export.Addin.App))]
[assembly: CommandClass(typeof(TR.Export.Addin.Commands))]

namespace TR.Export.Addin;

/// <summary>
/// Entry point called by AutoCAD / Civil 3D when the assembly is loaded (NETLOAD or autoload bundle).
/// Owns the dependency injection container for the lifetime of the add-in.
/// </summary>
public sealed class App : IExtensionApplication
{
    private static ServiceProvider? _services;

    /// <summary>
    /// The add-in's service provider. AutoCAD creates command classes itself with a parameterless
    /// constructor, so commands resolve their dependencies from here instead of by constructor injection.
    /// </summary>
    internal static IServiceProvider Services =>
        _services ?? throw new InvalidOperationException("TR.Export.Addin has not been initialized.");

    public void Initialize()
    {
        _services = ServiceRegistration.BuildServiceProvider();

        var editor = Application.DocumentManager.MdiActiveDocument?.Editor;
        editor?.WriteMessage("\nTR.Export.Addin loaded. Type TREXPORTINFO to test.");
    }

    public void Terminate()
    {
        _services?.Dispose();
        _services = null;
    }
}
