using System.Globalization;
using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Serialization;

/// <summary>Form fields of an applyEdits request (application/x-www-form-urlencoded).</summary>
internal static class ApplyEditsForm
{
    public static IEnumerable<KeyValuePair<string, string>> Create(LayerEdits batch, bool rollbackOnFailure)
    {
        yield return new("rollbackOnFailure", rollbackOnFailure ? "true" : "false");

        if (batch.Adds.Count > 0)
        {
            yield return new("adds", ArcGisJson.Serialize(batch.Adds));
        }

        if (batch.Updates.Count > 0)
        {
            yield return new("updates", ArcGisJson.Serialize(batch.Updates));
        }

        if (batch.Deletes.Count > 0)
        {
            yield return new("deletes", string.Join(",", batch.Deletes.Select(id => id.ToString(CultureInfo.InvariantCulture))));
        }
    }
}

/// <summary>Body of an applyEdits response. Lists the service leaves out are read as empty.</summary>
internal sealed record ApplyEditsResponse(
    IReadOnlyList<EditResult>? AddResults,
    IReadOnlyList<EditResult>? UpdateResults,
    IReadOnlyList<EditResult>? DeleteResults)
{
    public ApplyEditsResult ToResult() => new(AddResults ?? [], UpdateResults ?? [], DeleteResults ?? []);
}

/// <summary>The part of a layer description (GET {service}/{layerId}?f=json) the client uses.</summary>
internal sealed record LayerInfoResponse(int? MaxRecordCount, string? ObjectIdField, LayerExtentResponse? Extent)
{
    /// <summary>latestWkid (current EPSG code) when present, otherwise wkid.</summary>
    public SpatialReference? SpatialReference =>
        Extent?.SpatialReference is { } reference && (reference.LatestWkid ?? reference.Wkid) is { } wkid
            ? new SpatialReference(wkid)
            : null;
}

internal sealed record LayerExtentResponse(SpatialReferenceResponse? SpatialReference);

internal sealed record SpatialReferenceResponse(int? Wkid, int? LatestWkid);
