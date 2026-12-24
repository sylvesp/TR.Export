using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TR.Export.ArcGis.Models;
using TR.Export.ArcGis.Services;

namespace TR.Export.ArcGis.Tests.TestSupport;

/// <summary>
/// A fake feature service with the three target layers: points (id 0), lines (id 1) holding
/// <paramref name="lineRecords"/>, polygons (id 2) holding <see cref="PolygonRecords"/>.
/// Answers the service and layer descriptions, pages query results by resultOffset / resultRecordCount,
/// and accepts every applyEdits edit. Builds a <see cref="FeatureSyncService"/> on top of it.
/// </summary>
internal sealed class FakeFeatureLayer
{
    public const string PointsLayerName = "Design Points";
    public const string LinesLayerName = "Design Lines";
    public const string PolygonsLayerName = "Design Polygons";
    public const string ObjectIdField = "OBJECTID";

    private readonly IReadOnlyList<RemoteRecord> _lineRecords;
    private readonly int _maxRecordCount;

    /// <param name="linesOnly">Configure only the lines layer (points and polygons layer names left empty).</param>
    public FakeFeatureLayer(IReadOnlyList<RemoteRecord> lineRecords, int maxRecordCount = 1000, bool linesOnly = false)
    {
        _lineRecords = lineRecords;
        _maxRecordCount = maxRecordCount;
        Handler = new StubHttpMessageHandler(Respond);

        var settings = ConfigureOptions(new FeatureServiceOptions { ServiceUrl = FeatureServiceStub.ServiceUrl });
        if (linesOnly)
        {
            (settings.PointsLayerName, settings.PolygonsLayerName) = (null, null);
        }

        var options = Options.Create(settings);
        var client = new FeatureServiceClient(new HttpClient(Handler), options, NullLogger<FeatureServiceClient>.Instance);
        SyncService = new FeatureSyncService(client, options, NullLogger<FeatureSyncService>.Instance);
    }

    /// <summary>Records of the polygons layer (id 2).</summary>
    public IReadOnlyList<RemoteRecord> PolygonRecords { get; init; } = [];

    /// <summary>The origin of the layers' own records; the tests synchronize this origin.</summary>
    public const string Origin = "test.dwg";

    /// <summary>
    /// Records of other drawings in the lines layer, returned by every query even though their origin does not match:
    /// they stand for a server that compares more loosely (e.g. case-insensitively) than the synchronization.
    /// </summary>
    public IReadOnlyList<(RemoteRecord Record, string Origin)> ForeignLineRecords { get; init; } = [];

    /// <summary>Positions (0-based) in an applyEdits request's adds that the fake rejects; it accepts all others.</summary>
    public IReadOnlySet<int> RejectedAdds { get; init; } = new HashSet<int>();

    /// <summary>Spatial reference wkid per layer id (points, lines, polygons); null reports none.</summary>
    public IReadOnlyList<int?> Wkids { get; init; } = [null, null, null];

    public StubHttpMessageHandler Handler { get; }

    public FeatureSyncService SyncService { get; }

    /// <summary>"GET /…/FeatureServer", "POST /…/1/query", … in request order.</summary>
    public IEnumerable<string> RequestLines =>
        Handler.Requests.Select(request => $"{request.Method} {request.Uri.AbsolutePath.Split("/FeatureServer")[1]}");

    /// <summary>Sets the three layer names of the fake service.</summary>
    public static FeatureServiceOptions ConfigureOptions(FeatureServiceOptions options)
    {
        options.PointsLayerName = PointsLayerName;
        options.LinesLayerName = LinesLayerName;
        options.PolygonsLayerName = PolygonsLayerName;
        return options;
    }

    private string Respond(RecordedRequest request)
    {
        var path = request.Uri.AbsolutePath;
        if (path.EndsWith("/query", StringComparison.Ordinal))
        {
            return QueryPage(RecordsOf(LayerIdOf(path)), request.Body);
        }

        if (path.EndsWith("/applyEdits", StringComparison.Ordinal))
        {
            return ApplyEdits(request.Body);
        }

        return path.EndsWith("/FeatureServer", StringComparison.Ordinal) ? ServiceInfo() : LayerInfo(LayerIdOf(path));
    }

    private static string ServiceInfo() =>
        $$"""{"layers":[{"id":0,"name":"{{PointsLayerName}}"},{"id":1,"name":"{{LinesLayerName}}"},{"id":2,"name":"{{PolygonsLayerName}}"}]}""";

    private string LayerInfo(int layerId) => JsonSerializer.Serialize(new
    {
        maxRecordCount = _maxRecordCount,
        objectIdField = ObjectIdField,
        extent = Wkids[layerId] is { } wkid ? new { spatialReference = new { wkid } } : null,
    });

    /// <summary>The layer's rows: its records with origin <see cref="Origin"/>, then the foreign ones (lines only).</summary>
    private List<(RemoteRecord Record, string Origin)> RecordsOf(int layerId) => layerId switch
    {
        1 => [.. _lineRecords.Select(record => (record, Origin)), .. ForeignLineRecords],
        2 => [.. PolygonRecords.Select(record => (record, Origin))],
        _ => [],
    };

    /// <summary>The layer id is the path segment after FeatureServer, e.g. 1 in …/FeatureServer/1/query.</summary>
    private static int LayerIdOf(string path) =>
        int.Parse(path.Split("/FeatureServer/")[1].Split('/')[0], CultureInfo.InvariantCulture);

    /// <summary>Pages the rows. Ignores the where clause, like a server whose comparison is looser than ours.</summary>
    private static string QueryPage(List<(RemoteRecord Record, string Origin)> rows, string body)
    {
        var offset = int.Parse(FeatureServiceStub.FormValue(body, "resultOffset")!, CultureInfo.InvariantCulture);
        var count = int.Parse(FeatureServiceStub.FormValue(body, "resultRecordCount")!, CultureInfo.InvariantCulture);

        var features = rows.Skip(offset).Take(count).Select(row => new { attributes = ToAttributes(row.Record, row.Origin) });
        return JsonSerializer.Serialize(new { features, exceededTransferLimit = offset + count < rows.Count });
    }

    private static Dictionary<string, object?> ToAttributes(RemoteRecord record, string origin) => new()
    {
        [ObjectIdField] = record.ObjectId,
        [EntityFeature.Fields.Uid] = record.Uid.ToString("B").ToUpperInvariant(),
        [EntityFeature.Fields.ContentHash] = record.ContentHash,
        [EntityFeature.Fields.Origin] = origin,
    };

    private string ApplyEdits(string body)
    {
        var deletes = FeatureServiceStub.FormValue(body, "deletes");
        return JsonSerializer.Serialize(new
        {
            addResults = Results(CountJsonArray(FeatureServiceStub.FormValue(body, "adds")), RejectedAdds),
            updateResults = Successes(CountJsonArray(FeatureServiceStub.FormValue(body, "updates"))),
            deleteResults = Successes(deletes is null ? 0 : deletes.Split(',').Length),
        });
    }

    private static IEnumerable<object> Successes(int count) => Results(count, new HashSet<int>());

    private static IEnumerable<object> Results(int count, IReadOnlySet<int> rejected) =>
        Enumerable.Range(0, count).Select(index => rejected.Contains(index) ? Rejection(index) : Success(index));

    private static object Success(int index) => new { objectId = index + 1, success = true };

    private static object Rejection(int index) =>
        new { objectId = index + 1, success = false, error = new { code = 1000, description = "Rejected by the fake." } };

    private static int CountJsonArray(string? json) =>
        json is null ? 0 : JsonDocument.Parse(json).RootElement.GetArrayLength();
}
