using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.Civil.ApplicationServices;
using Autodesk.Civil.Settings;

namespace TR.Export.Db.Services.CoordinateSystems;

/// <summary>The drawing's coordinate system as assigned in Civil 3D (Drawing Settings → Units and Zone).</summary>
internal static class DrawingCoordinateSystem
{
    /// <summary>The coordinate system code (an AutoCAD / CS-MAP id, e.g. "CA83-VIF").</summary>
    /// <exception cref="ExportPreconditionException">No coordinate system is assigned.</exception>
    public static string Code(Database database)
    {
        SettingsUnitZone unitZone = CivilDocument.GetCivilDocument(database).Settings.DrawingSettings.UnitZoneSettings;
        var code = unitZone.CoordinateSystemCode;

        return string.IsNullOrWhiteSpace(code)
            ? throw new ExportPreconditionException(
                "The drawing has no coordinate system assigned. Assign one in Civil 3D: Drawing Settings → Units and Zone.")
            : code;
    }
}
