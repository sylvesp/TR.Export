namespace TR.Export.ArcGis.Models;

/// <summary>Outcome of a synchronization, summed over the layers.</summary>
/// <param name="Added">Features sent as adds.</param>
/// <param name="Updated">Features sent as updates (content hash changed).</param>
/// <param name="Unchanged">Features already up to date; nothing sent.</param>
/// <param name="Deleted">Records sent as deletes.</param>
/// <param name="Rejected">Edits the service rejected, with the entity's handle; the counts above include them.</param>
public sealed record SyncSummary(int Added, int Updated, int Unchanged, int Deleted, IReadOnlyList<RejectedEdit> Rejected)
{
    public static SyncSummary Empty { get; } = new(0, 0, 0, 0, []);

    public SyncSummary Plus(SyncSummary other) => new(
        Added + other.Added,
        Updated + other.Updated,
        Unchanged + other.Unchanged,
        Deleted + other.Deleted,
        [.. Rejected, .. other.Rejected]);
}
