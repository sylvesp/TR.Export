namespace TR.Export.ArcGis;

/// <summary>
/// The feature service rejected a request. ArcGIS reports this as <c>{"error":{…}}</c> in the body,
/// usually with HTTP status 200, so it is not caught by the HTTP status check.
/// </summary>
public sealed class FeatureServiceException : Exception
{
    public FeatureServiceException(int code, string message, IReadOnlyList<string> details)
        : base($"ArcGIS error {code}: {message}")
    {
        Code = code;
        Details = details;
    }

    /// <summary>A problem the client detected itself, e.g. a layer name the service doesn't have. <see cref="Code"/> is 0.</summary>
    public FeatureServiceException(string message)
        : base(message)
    {
        Details = [];
    }

    /// <summary>The ArcGIS error code, e.g. 400 or 498 (invalid token); 0 for problems the client detected.</summary>
    public int Code { get; }

    public IReadOnlyList<string> Details { get; }
}
