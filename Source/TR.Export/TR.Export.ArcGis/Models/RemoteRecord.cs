namespace TR.Export.ArcGis.Models;

/// <summary>A record already in the feature layer, as far as the synchronization needs it.</summary>
public sealed record RemoteRecord(long ObjectId, Guid Uid, string? ContentHash);
