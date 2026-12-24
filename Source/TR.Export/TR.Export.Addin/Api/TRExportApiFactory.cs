using Symetri.Contracts.Desktop.ProductApi;
using TR.Export.API.Contracts;

namespace TR.Export.Addin.Api;

/// <summary>Hands out the TR.Export API (TR.Export.API) to the AI tooling and other clients.</summary>
/// <remarks>
/// AutoCAD has no way for one add-in to hand an object to another. So the AI tooling finds this class itself: it
/// identifies the product by its already-loaded main assembly (this one) and creates the ONE
/// <see cref="ISymetriApiFactory"/> implementer in it. That is why it needs a parameterless constructor and holds
/// no state.
/// </remarks>
internal sealed class TRExportApiFactory : ISymetriApiFactory
{
    private static readonly Dictionary<Type, Func<object>> Services = new()
    {
        [typeof(ITRExportApi)] = () => new TRExportApi(),
    };

    public T CreateInstance<T>() =>
        Services.TryGetValue(typeof(T), out var create)
            ? (T)create()
            : throw new NotSupportedException($"TR.Export does not provide {typeof(T).FullName}.");
}
