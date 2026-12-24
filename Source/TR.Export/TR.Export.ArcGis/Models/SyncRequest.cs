namespace TR.Export.ArcGis.Models;

/// <summary>What to synchronize with the feature layers.</summary>
/// <param name="Origin">The drawing name; only the layers' records with this origin are read and compared.</param>
/// <param name="Features">The drawing's current features; each goes to the layer matching its geometry type.</param>
/// <param name="DeleteMissing">
/// True when <paramref name="Features"/> is the complete set for the origin (All): records whose uid is not among
/// the features are deleted, as are duplicate records. False for a selection: only records of features that moved to
/// another layer are deleted.
/// </param>
public sealed record SyncRequest(string Origin, IReadOnlyList<EntityFeature> Features, bool DeleteMissing)
{
    /// <summary>
    /// Uids whose records are never deleted, even with <see cref="DeleteMissing"/>: entities still in the drawing
    /// whose feature could not be built this run, so they are not among <see cref="Features"/>.
    /// </summary>
    public IReadOnlySet<Guid> KeepUids { get; init; } = new HashSet<Guid>();
}
