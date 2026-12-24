using System.Text.Json;
using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Services;

/// <summary>
/// Writes a feature as compact JSON with a fixed layout, the input of the content hash:
/// <c>{"attributes":{…sorted by field name…},"geometry":{…}}</c>.
/// <list type="bullet">
/// <item>All attributes from <see cref="EntityFeature.ToAttributes"/> except content_hash, so attributes added by
/// derived models are included automatically.</item>
/// <item>Coordinates are rounded to <see cref="CoordinateDecimals"/> decimals (layer units), so floating-point noise
/// from the projection does not count as a change.</item>
/// </list>
/// </summary>
internal static class CanonicalFeatureWriter
{
    public const int CoordinateDecimals = 4;

    public static byte[] Write(EntityFeature feature)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            WriteAttributes(writer, feature);
            writer.WritePropertyName("geometry");
            WriteGeometry(writer, feature.Geometry);
            writer.WriteEndObject();
        }

        return stream.ToArray();
    }

    private static void WriteAttributes(Utf8JsonWriter writer, EntityFeature feature)
    {
        var attributes = feature.ToAttributes()
            .Where(attribute => attribute.Key != EntityFeature.Fields.ContentHash)
            .OrderBy(attribute => attribute.Key, StringComparer.Ordinal);

        writer.WriteStartObject("attributes");
        foreach (var (name, value) in attributes)
        {
            writer.WritePropertyName(name);
            JsonSerializer.Serialize(writer, value, value?.GetType() ?? typeof(object));
        }

        writer.WriteEndObject();
    }

    private static void WriteGeometry(Utf8JsonWriter writer, Geometry? geometry)
    {
        if (geometry is null)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteStartObject();
        writer.WriteString("type", geometry.GetType().Name);
        writer.WritePropertyName("wkid");
        JsonSerializer.Serialize(writer, geometry.SpatialReference?.Wkid);
        writer.WritePropertyName("coordinates");
        WriteCoordinates(writer, geometry);
        writer.WriteEndObject();
    }

    private static void WriteCoordinates(Utf8JsonWriter writer, Geometry geometry)
    {
        switch (geometry)
        {
            case PointGeometry point:
                WriteCoordinate(writer, new Coordinate(point.X, point.Y, point.Z));
                break;
            case PolylineGeometry polyline:
                WriteParts(writer, polyline.Paths);
                break;
            case PolygonGeometry polygon:
                WriteParts(writer, polygon.Rings);
                break;
            default:
                throw new NotSupportedException($"Cannot hash {geometry.GetType().Name}.");
        }
    }

    private static void WriteParts(Utf8JsonWriter writer, IReadOnlyList<IReadOnlyList<Coordinate>> parts)
    {
        writer.WriteStartArray();
        foreach (var part in parts)
        {
            writer.WriteStartArray();
            foreach (var coordinate in part)
            {
                WriteCoordinate(writer, coordinate);
            }

            writer.WriteEndArray();
        }

        writer.WriteEndArray();
    }

    private static void WriteCoordinate(Utf8JsonWriter writer, Coordinate coordinate)
    {
        writer.WriteStartArray();
        writer.WriteNumberValue(Round(coordinate.X));
        writer.WriteNumberValue(Round(coordinate.Y));
        if (coordinate.Z is { } z)
        {
            writer.WriteNumberValue(Round(z));
        }

        writer.WriteEndArray();
    }

    /// <summary>Rounds and turns -0 into 0, so -0.00001 and 0.00001 hash the same.</summary>
    private static double Round(double value) =>
        Math.Round(value, CoordinateDecimals, MidpointRounding.AwayFromZero) + 0.0;
}
