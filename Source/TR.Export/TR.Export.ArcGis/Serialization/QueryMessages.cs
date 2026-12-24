using System.Globalization;
using System.Text.Json;
using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Serialization;

/// <summary>Form fields of one page of a query request (application/x-www-form-urlencoded).</summary>
internal static class QueryForm
{
    public static IEnumerable<KeyValuePair<string, string>> Create(AttributeQuery query, int offset)
    {
        yield return new("where", query.Where);
        yield return new("outFields", string.Join(",", query.OutFields));
        yield return new("returnGeometry", "false");
        yield return new("orderByFields", query.OrderByField);
        yield return new("resultOffset", offset.ToString(CultureInfo.InvariantCulture));
        yield return new("resultRecordCount", query.PageSize.ToString(CultureInfo.InvariantCulture));
    }
}

/// <summary>Body of a query response page.</summary>
internal sealed record QueryResponse(IReadOnlyList<QueryFeature>? Features, bool? ExceededTransferLimit)
{
    /// <summary>More pages follow. An empty page ends the loop even if the flag is set.</summary>
    public bool HasMore => ExceededTransferLimit == true && Features is { Count: > 0 };

    public IEnumerable<IReadOnlyDictionary<string, JsonElement>> Rows() =>
        (Features ?? []).Select(feature => feature.Attributes).OfType<Dictionary<string, JsonElement>>();
}

internal sealed record QueryFeature(Dictionary<string, JsonElement>? Attributes);

/// <summary>The part of a feature service description (GET {service}?f=json) the client uses.</summary>
internal sealed record ServiceInfoResponse(IReadOnlyList<ServiceLayerEntry>? Layers);

internal sealed record ServiceLayerEntry(int Id, string? Name);
