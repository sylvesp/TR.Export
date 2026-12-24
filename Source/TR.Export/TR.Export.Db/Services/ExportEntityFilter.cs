using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using TR.Export.Db.Contracts;

namespace TR.Export.Db.Services;

/// <summary>
/// Allowed types = the entity types a geometry converter is registered for (see <see cref="IGeometryFactory"/>).
/// Registering a new converter makes its type exportable, including in the add-in's selection prompt.
/// </summary>
internal sealed class ExportEntityFilter : IExportEntityFilter
{
    private readonly RXClass[] _allowedClasses;

    public ExportEntityFilter(IGeometryFactory geometryFactory)
    {
        AllowedEntityTypes = geometryFactory.SupportedEntityTypes;
        _allowedClasses = [.. AllowedEntityTypes.Select(RXObject.GetClass)];
    }

    public IReadOnlyList<Type> AllowedEntityTypes { get; }

    public bool IsAllowed(ObjectId id) =>
        _allowedClasses.Any(allowedClass => id.ObjectClass.IsDerivedFrom(allowedClass));
}
