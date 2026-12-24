using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;

namespace TR.Export.Addin.Selection;

/// <summary>Picks random (lightweight) polylines from model space, e.g. to try out an export.</summary>
internal static class RandomPolylineSelection
{
    private static readonly RXClass PolylineClass = RXObject.GetClass(typeof(Polyline));

    /// <summary>
    /// Up to <paramref name="maxCount"/> distinct polylines from model space, in random order; all of them when
    /// model space has fewer. The type is read from the object id, so no entity is opened.
    /// </summary>
    public static ObjectId[] Pick(Database database, int maxCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxCount);

        var polylines = ModelSpacePolylines(database);
        Random.Shared.Shuffle(polylines);
        return polylines[..Math.Min(maxCount, polylines.Length)];
    }

    private static ObjectId[] ModelSpacePolylines(Database database)
    {
        using var transaction = database.TransactionManager.StartOpenCloseTransaction();
        var modelSpaceId = SymbolUtilityServices.GetBlockModelSpaceId(database);
        var modelSpace = (BlockTableRecord)transaction.GetObject(modelSpaceId, OpenMode.ForRead);

        return [.. modelSpace.Cast<ObjectId>().Where(IsPolyline)];
    }

    private static bool IsPolyline(ObjectId id) => !id.IsErased && id.ObjectClass == PolylineClass;
}
