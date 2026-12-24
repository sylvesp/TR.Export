using System.Text.Json;
using System.Text.Json.Serialization;
using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Serialization;

/// <summary>JSON settings and helpers for the ArcGIS REST API.</summary>
internal static class ArcGisJson
{
    /// <summary>camelCase names, case-insensitive reading, nulls left out, ArcGIS geometry and coordinate formats.</summary>
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

    /// <summary>
    /// Reads a service response. Throws <see cref="FeatureServiceException"/> when the body is an ArcGIS error.
    /// </summary>
    public static T ReadResponse<T>(string json)
    {
        var error = JsonSerializer.Deserialize<ErrorResponse>(json, Options)?.Error;
        if (error is not null)
        {
            throw new FeatureServiceException(error.Code, error.Message ?? "Unknown error.", error.Details ?? []);
        }

        return JsonSerializer.Deserialize<T>(json, Options)
            ?? throw new JsonException($"Empty response; expected {typeof(T).Name}.");
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };
        options.Converters.Add(new GeometryJsonConverter());
        options.Converters.Add(new CoordinateJsonConverter());
        return options;
    }

    private sealed record ErrorResponse(ErrorBody? Error);

    private sealed record ErrorBody(int Code, string? Message, IReadOnlyList<string>? Details);
}
