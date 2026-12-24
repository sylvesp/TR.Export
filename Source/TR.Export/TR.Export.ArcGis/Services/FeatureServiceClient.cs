using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TR.Export.ArcGis.Contracts;
using TR.Export.ArcGis.Models;
using TR.Export.ArcGis.Serialization;

namespace TR.Export.ArcGis.Services;

/// <summary>
/// <see cref="IFeatureServiceClient"/> over the ArcGIS REST API. Created by IHttpClientFactory as a typed client.
/// Every await uses ConfigureAwait(false), so a caller on AutoCAD's main thread can block on the task without deadlocking.
/// </summary>
internal sealed class FeatureServiceClient(
    HttpClient httpClient,
    IOptions<FeatureServiceOptions> options,
    ILogger<FeatureServiceClient> logger) : IFeatureServiceClient
{
    private const string DefaultObjectIdField = "OBJECTID";

    private readonly FeatureServiceOptions _options = options.Value;

    public async Task<int> FindLayerIdAsync(string layerName, CancellationToken cancellationToken)
    {
        var ids = await FindLayerIdsAsync([layerName], cancellationToken).ConfigureAwait(false);
        return ids[layerName];
    }

    public async Task<IReadOnlyDictionary<string, int>> FindLayerIdsAsync(
        IReadOnlyCollection<string> layerNames, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(layerNames);

        var service = await GetAsync<ServiceInfoResponse>(ServiceUri(), cancellationToken).ConfigureAwait(false);
        return layerNames
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToDictionary(name => name, name => LayerId(service, name), StringComparer.OrdinalIgnoreCase);
    }

    private static int LayerId(ServiceInfoResponse service, string layerName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(layerName);

        var layer = service.Layers?.FirstOrDefault(entry =>
            string.Equals(entry.Name, layerName, StringComparison.OrdinalIgnoreCase));
        return layer?.Id ?? throw new FeatureServiceException($"The feature service has no layer named '{layerName}'.");
    }

    public async Task<LayerInfo> GetLayerInfoAsync(int layerId, CancellationToken cancellationToken)
    {
        var response = await GetAsync<LayerInfoResponse>(LayerUri(layerId, operation: null), cancellationToken).ConfigureAwait(false);

        var maxRecordCount = response.MaxRecordCount is > 0 ? response.MaxRecordCount.Value : _options.DefaultMaxRecordCount;
        var objectIdField = string.IsNullOrEmpty(response.ObjectIdField) ? DefaultObjectIdField : response.ObjectIdField;
        return new LayerInfo(maxRecordCount, objectIdField, response.SpatialReference);
    }

    public async Task<IReadOnlyList<IReadOnlyDictionary<string, JsonElement>>> QueryAttributesAsync(
        int layerId, AttributeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var rows = new List<IReadOnlyDictionary<string, JsonElement>>();
        QueryResponse page;
        do
        {
            logger.LogDebug("Querying layer {LayerId} from record {Offset}.", layerId, rows.Count);
            var form = QueryForm.Create(query, offset: rows.Count);
            page = await PostFormAsync<QueryResponse>(LayerUri(layerId, "query"), form, cancellationToken).ConfigureAwait(false);
            rows.AddRange(page.Rows());
        }
        while (page.HasMore);

        return rows;
    }

    public async Task<ApplyEditsResult> ApplyEditsAsync(int layerId, LayerEdits edits, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(edits);
        if (edits.Count == 0)
        {
            return ApplyEditsResult.Empty;
        }

        var layer = await GetLayerInfoAsync(layerId, cancellationToken).ConfigureAwait(false);
        var batches = EditBatcher.Split(edits, layer.MaxRecordCount);

        var result = ApplyEditsResult.Empty;
        for (var index = 0; index < batches.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            logger.LogDebug(
                "Applying edits batch {Batch} of {BatchCount} ({EditCount} edits) to layer {LayerId}.",
                index + 1, batches.Count, batches[index].Count, layerId);

            var batchResult = await SendApplyEditsAsync(layerId, batches[index], cancellationToken).ConfigureAwait(false);
            result = result.Append(batchResult);
        }

        return result;
    }

    private async Task<ApplyEditsResult> SendApplyEditsAsync(int layerId, LayerEdits batch, CancellationToken cancellationToken)
    {
        var form = ApplyEditsForm.Create(batch, _options.RollbackOnFailure);
        var body = await PostFormAsync<ApplyEditsResponse>(LayerUri(layerId, "applyEdits"), form, cancellationToken).ConfigureAwait(false);
        return body.ToResult();
    }

    private async Task<T> GetAsync<T>(Uri uri, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(uri, cancellationToken).ConfigureAwait(false);
        return await ReadAsync<T>(response, cancellationToken).ConfigureAwait(false);
    }

    private async Task<T> PostFormAsync<T>(
        Uri uri, IEnumerable<KeyValuePair<string, string>> form, CancellationToken cancellationToken)
    {
        using var content = new FormUrlEncodedContent(form);
        using var response = await httpClient.PostAsync(uri, content, cancellationToken).ConfigureAwait(false);
        return await ReadAsync<T>(response, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        return ArcGisJson.ReadResponse<T>(json);
    }

    /// <summary>{ServiceUrl}?f=json</summary>
    private Uri ServiceUri() => new($"{ServiceUrlText()}?f=json");

    /// <summary>{ServiceUrl}/{layerId}[/{operation}]?f=json</summary>
    private Uri LayerUri(int layerId, string? operation)
    {
        var path = operation is null ? $"{ServiceUrlText()}/{layerId}" : $"{ServiceUrlText()}/{layerId}/{operation}";
        return new Uri($"{path}?f=json");
    }

    // ServiceUrl is checked by the options validation in ArcGisServiceRegistration.
    private string ServiceUrlText() => _options.ServiceUrl!.AbsoluteUri.TrimEnd('/');
}
