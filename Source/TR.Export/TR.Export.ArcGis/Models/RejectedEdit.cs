namespace TR.Export.ArcGis.Models;

/// <summary>An edit the feature service rejected.</summary>
/// <param name="Handle">
/// The source entity's handle for a rejected add or update; null for a rejected delete, which has no entity.
/// </param>
/// <param name="Error">The service's reason, when it gave one.</param>
public sealed record RejectedEdit(long? Handle, EditError? Error);
