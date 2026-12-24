using System.Text.Json.Nodes;
using TR.Export.ArcGis.Models;
using TR.Export.ArcGis.Serialization;

namespace TR.Export.ArcGis.Tests;

/// <summary>The JSON sent to ArcGIS must match the REST API's geometry format exactly.</summary>
public class GeometrySerializationTests
{
    [Fact]
    public void Feature_WithPolylineZ_SerializesToArcGisFormat()
    {
        var feature = new Feature(
            new PolylineGeometry([[new Coordinate(1, 2, 3), new Coordinate(4, 5, 6)]]) { SpatialReference = new SpatialReference(2056) },
            new Dictionary<string, object?> { ["Name"] = "Road", ["Length"] = 5.2 });

        AssertJsonEqual(
            """
            {
              "geometry": { "paths": [[[1, 2, 3], [4, 5, 6]]], "hasZ": true, "spatialReference": { "wkid": 2056 } },
              "attributes": { "Name": "Road", "Length": 5.2 }
            }
            """,
            ArcGisJson.Serialize(feature));
    }

    [Fact]
    public void Point_Without_Z_LeavesZAndSpatialReferenceOut()
    {
        var feature = new Feature(new PointGeometry(10, 20), new Dictionary<string, object?>());

        AssertJsonEqual("""{ "geometry": { "x": 10, "y": 20 }, "attributes": {} }""", ArcGisJson.Serialize(feature));
    }

    [Fact]
    public void Polygon_Without_Z_WritesTwoValueCoordinates()
    {
        var ring = new[] { new Coordinate(0, 0), new Coordinate(1, 0), new Coordinate(1, 1), new Coordinate(0, 0) };
        var feature = new Feature(new PolygonGeometry([ring]), new Dictionary<string, object?>());

        AssertJsonEqual(
            """{ "geometry": { "rings": [[[0, 0], [1, 0], [1, 1], [0, 0]]], "hasZ": false }, "attributes": {} }""",
            ArcGisJson.Serialize(feature));
    }

    private static void AssertJsonEqual(string expected, string actual) =>
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual)), $"Actual JSON: {actual}");
}
