using Autodesk.AutoCAD.DatabaseServices;

namespace TR.Export.Db.Services.CoordinateSystems;

/// <summary>
/// Maps EPSG codes (ArcGIS wkids) to AutoCAD coordinate system ids. Built once from AutoCAD's coordinate system
/// library on first use, which takes a moment; when several ids share an EPSG code, the first one is used.
/// </summary>
internal static class GeoCoordinateSystemCatalog
{
    private static readonly Lazy<IReadOnlyDictionary<int, string>> IdsByEpsg = new(LoadIdsByEpsg);

    public static string? FindIdByEpsg(int epsgCode) => IdsByEpsg.Value.GetValueOrDefault(epsgCode);

    private static IReadOnlyDictionary<int, string> LoadIdsByEpsg()
    {
        var ids = new Dictionary<int, string>();
        foreach (var coordinateSystem in GeoCoordinateSystem.CreateAll())
        {
            using (coordinateSystem)
            {
                if (coordinateSystem.EPSGcode > 0)
                {
                    ids.TryAdd(coordinateSystem.EPSGcode, coordinateSystem.ID);
                }
            }
        }

        return ids;
    }
}
