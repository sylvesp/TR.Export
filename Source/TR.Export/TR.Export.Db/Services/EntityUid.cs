using Autodesk.AutoCAD.DatabaseServices;

namespace TR.Export.Db.Services;

/// <summary>The uid of an entity's feature: the same drawing name and handle always give the same uid.</summary>
internal static class EntityUid
{
    public static Guid Create(string drawingName, Handle handle) => DeterministicGuid.Create($"{drawingName}:{handle}");
}
