using Autodesk.AutoCAD.DatabaseServices;

namespace TR.Export.Db.Contracts;

/// <summary>
/// The entity types the export accepts. The export service filters with it, and the add-in uses
/// <see cref="AllowedEntityTypes"/> to filter its selection prompt, so both use the same list.
/// </summary>
public interface IExportEntityFilter
{
    /// <summary>The managed entity types that may be exported (derived types are allowed too).</summary>
    IReadOnlyList<Type> AllowedEntityTypes { get; }

    /// <summary>True when the object is of an allowed type. Checks the class only; the object is not opened.</summary>
    bool IsAllowed(ObjectId id);
}
