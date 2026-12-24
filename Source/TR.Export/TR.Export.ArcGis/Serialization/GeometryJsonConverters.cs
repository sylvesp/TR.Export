using System.Text.Json;
using System.Text.Json.Serialization;
using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Serialization;

/// <summary>
/// Writes a <see cref="Geometry"/> as its runtime type (point, polyline, polygon) without a type discriminator,
/// which is the ArcGIS format. Only handles properties declared as <see cref="Geometry"/>, so it does not recurse.
/// Write-only: the client never reads geometries.
/// </summary>
internal sealed class GeometryJsonConverter : JsonConverter<Geometry>
{
    public override Geometry Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        throw new NotSupportedException("Reading ArcGIS geometries is not supported.");

    public override void Write(Utf8JsonWriter writer, Geometry value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, value.GetType(), options);
}

/// <summary>Writes a <see cref="Coordinate"/> as <c>[x, y]</c> or <c>[x, y, z]</c>. Write-only.</summary>
internal sealed class CoordinateJsonConverter : JsonConverter<Coordinate>
{
    public override Coordinate Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        throw new NotSupportedException("Reading ArcGIS coordinates is not supported.");

    public override void Write(Utf8JsonWriter writer, Coordinate value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        writer.WriteNumberValue(value.X);
        writer.WriteNumberValue(value.Y);
        if (value.Z.HasValue)
        {
            writer.WriteNumberValue(value.Z.Value);
        }

        writer.WriteEndArray();
    }
}
