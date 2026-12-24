namespace TR.Export.ArcGis.Contracts;

/// <summary>
/// Supplies the ArcGIS access token sent with every feature service request.
/// The default implementation returns no token (anonymous access). To add authentication, register an
/// implementation before calling <see cref="ArcGisServiceRegistration.AddTRExportArcGis"/>.
/// Tokens must come from a secure store and must never be logged.
/// </summary>
public interface IAccessTokenProvider
{
    /// <summary>Returns the current token, or null to send the request without one.</summary>
    ValueTask<string?> GetAccessTokenAsync(CancellationToken cancellationToken);
}
