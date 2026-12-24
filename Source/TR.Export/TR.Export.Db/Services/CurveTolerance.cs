using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.Civil;
using Autodesk.Civil.ApplicationServices;
using Autodesk.Civil.Settings;

namespace TR.Export.Db.Services;

/// <summary>
/// The curve tolerance of ±1 US survey foot, converted to the drawing's Civil 3D units
/// (Drawing Settings → Units and Zone). Read from the database, so it stays headless.
/// </summary>
internal static class CurveTolerance
{
    private const double UsSurveyFootInMeters = 1200.0 / 3937.0;
    private const double InternationalFootInMeters = 0.3048;

    public static double InDrawingUnits(Database database)
    {
        var unitZone = CivilDocument.GetCivilDocument(database).Settings.DrawingSettings.UnitZoneSettings;
        return unitZone.DrawingUnits switch
        {
            DrawingUnitType.Meters => UsSurveyFootInMeters,
            DrawingUnitType.Feet => FeetTolerance(unitZone.ImperialToMetricConversion),
            var other => throw new NotSupportedException($"Civil 3D drawing units '{other}' are not supported; use feet or meters."),
        };
    }

    /// <summary>1 when the drawing's feet are US survey feet; slightly more when they are international feet.</summary>
    private static double FeetTolerance(ImperialToMetricConversionType conversion) =>
        conversion == ImperialToMetricConversionType.UsSurveyFoot ? 1.0 : UsSurveyFootInMeters / InternationalFootInMeters;
}
