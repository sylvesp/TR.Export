using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TR.Export.ArcGis.Models;
using TR.Export.ArcGis.Services;

namespace TR.Export.ArcGis.Tests.TestSupport;

/// <summary>
/// A fake feature service: answers the layer description with the given maxRecordCount and every applyEdits
/// request with a success result per edit. Builds a <see cref="FeatureServiceClient"/> on top of it.
/// </summary>
internal sealed class FeatureServiceStub
{
    public static readonly Uri ServiceUrl = new("https://example.test/arcgis/rest/services/Test/FeatureServer");

    public FeatureServiceStub(int? maxRecordCount, int defaultMaxRecordCount = 1000)
    {
        Handler = new StubHttpMessageHandler(request => Respond(request, maxRecordCount));
        var options = Options.Create(new FeatureServiceOptions
        {
            ServiceUrl = ServiceUrl,
            DefaultMaxRecordCount = defaultMaxRecordCount,
        });
        Client = new FeatureServiceClient(new HttpClient(Handler), options, NullLogger<FeatureServiceClient>.Instance);
    }

    public StubHttpMessageHandler Handler { get; }

    public FeatureServiceClient Client { get; }

    public static LayerEdits Adds(int count) => new()
    {
        Adds = [.. Enumerable.Range(1, count).Select(i => new Feature(new PointGeometry(i, i), new Dictionary<string, object?> { ["Name"] = $"F{i}" }))],
    };

    private static string Respond(RecordedRequest request, int? maxRecordCount)
    {
        if (request.Method == HttpMethod.Get)
        {
            return maxRecordCount is null ? "{}" : $$"""{"maxRecordCount":{{maxRecordCount}}}""";
        }

        var adds = CountJsonArray(FormValue(request.Body, "adds"));
        var results = Enumerable.Range(1, adds).Select(i => new { objectId = i, success = true });
        return JsonSerializer.Serialize(new { addResults = results, updateResults = Array.Empty<object>(), deleteResults = Array.Empty<object>() });
    }

    public static string? FormValue(string formBody, string name) => formBody
        .Split('&')
        .Select(pair => pair.Split('=', 2))
        .Where(pair => pair[0] == name)
        .Select(pair => WebUtility.UrlDecode(pair[1]))
        .FirstOrDefault();

    private static int CountJsonArray(string? json) =>
        json is null ? 0 : JsonDocument.Parse(json).RootElement.GetArrayLength();
}
