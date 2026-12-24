using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Tests.TestSupport;

internal static class TestFeatures
{
    /// <summary>A two-point line: such a feature goes to the lines layer.</summary>
    public static PolylineGeometry Line { get; } = new([[new Coordinate(0, 0), new Coordinate(1, 1)]]);

    /// <summary>A closed square: such a feature goes to the polygons layer.</summary>
    public static PolygonGeometry Square { get; } = new(
        [[new Coordinate(0, 0), new Coordinate(0, 1), new Coordinate(1, 1), new Coordinate(1, 0), new Coordinate(0, 0)]]);

    /// <param name="geometry">Defaults to <see cref="Line"/>.</param>
    public static EntityFeature Create(Guid uid, string contentHash = "hash", Geometry? geometry = null) => new()
    {
        Uid = uid,
        Handle = 1,
        Origin = "test.dwg",
        Model = "Model",
        Level = "0",
        LineStyle = "ByLayer",
        Color = "#FFFFFF",
        Weight = -1,
        Geometry = geometry ?? Line,
        ContentHash = contentHash,
    };
}
