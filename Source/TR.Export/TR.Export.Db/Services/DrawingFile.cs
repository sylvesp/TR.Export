using Autodesk.AutoCAD.DatabaseServices;

namespace TR.Export.Db.Services;

/// <summary>
/// The drawing's file, read from the database only (headless).
/// A new drawing that was never saved reports the template it was created from (*.dwt) as its file name,
/// or none at all, so both count as "not saved".
/// </summary>
internal static class DrawingFile
{
    public static bool IsSaved(Database database)
    {
        var fileName = database.Filename;
        return !string.IsNullOrEmpty(fileName)
            && !fileName.EndsWith(".dwt", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>File name with extension, e.g. 0511957-Corridor.dwg.</summary>
    public static string Name(Database database) => Path.GetFileName(database.Filename);
}
