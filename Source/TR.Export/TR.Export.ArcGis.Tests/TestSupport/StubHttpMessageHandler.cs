using System.Net;
using System.Text;

namespace TR.Export.ArcGis.Tests.TestSupport;

/// <summary>A request as the stub received it. The body is read on receipt, before the content is disposed.</summary>
internal sealed record RecordedRequest(HttpMethod Method, Uri Uri, string Body, HttpRequestMessage Message);

/// <summary>Answers every request with JSON from <c>respond</c> and records the requests. No network access.</summary>
internal sealed class StubHttpMessageHandler(Func<RecordedRequest, string> respond) : HttpMessageHandler
{
    public List<RecordedRequest> Requests { get; } = [];

    public IEnumerable<RecordedRequest> ApplyEditsRequests =>
        Requests.Where(request => request.Uri.AbsolutePath.EndsWith("/applyEdits", StringComparison.Ordinal));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        var recorded = new RecordedRequest(request.Method, request.RequestUri!, body, request);
        Requests.Add(recorded);

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(respond(recorded), Encoding.UTF8, "application/json"),
        };
    }
}
