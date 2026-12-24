using System.Text.Json;
using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Services;

/// <summary>Reads <see cref="RemoteRecord"/>s from query rows. Field names are matched case-insensitively.</summary>
internal static class RemoteRecordReader
{
    /// <summary>
    /// Returns null for rows that are not ours to compare, update or delete: rows without an object id or a valid uid,
    /// and rows whose origin is not exactly <paramref name="origin"/> (ordinal, case-sensitive). The query already
    /// asks for the origin only, but the server's comparison may be looser (e.g. case-insensitive), so it is checked
    /// here again: a record of another drawing must never be touched.
    /// </summary>
    public static RemoteRecord? Read(IReadOnlyDictionary<string, JsonElement> row, string objectIdField, string origin)
    {
        if (!IsOfOrigin(row, origin))
        {
            return null;
        }

        if (!TryGetInt64(row, objectIdField, out var objectId) || !TryGetGuid(row, EntityFeature.Fields.Uid, out var uid))
        {
            return null;
        }

        return new RemoteRecord(objectId, uid, GetString(row, EntityFeature.Fields.ContentHash));
    }

    private static bool IsOfOrigin(IReadOnlyDictionary<string, JsonElement> row, string origin) =>
        string.Equals(GetString(row, EntityFeature.Fields.Origin), origin, StringComparison.Ordinal);

    private static bool TryGetInt64(IReadOnlyDictionary<string, JsonElement> row, string field, out long value)
    {
        value = 0;
        return Find(row, field) is { ValueKind: JsonValueKind.Number } element && element.TryGetInt64(out value);
    }

    private static bool TryGetGuid(IReadOnlyDictionary<string, JsonElement> row, string field, out Guid value)
    {
        value = Guid.Empty;
        return GetString(row, field) is { } text && Guid.TryParse(text, out value);
    }

    private static string? GetString(IReadOnlyDictionary<string, JsonElement> row, string field) =>
        Find(row, field) is { ValueKind: JsonValueKind.String } element ? element.GetString() : null;

    private static JsonElement? Find(IReadOnlyDictionary<string, JsonElement> row, string field)
    {
        foreach (var (name, value) in row)
        {
            if (string.Equals(name, field, StringComparison.OrdinalIgnoreCase))
            {
                return value;
            }
        }

        return null;
    }
}
