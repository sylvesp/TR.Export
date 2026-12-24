using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Services;

/// <summary>The edits that make the layer match the local features, plus the number of features left unchanged.</summary>
internal sealed record SyncPlan(LayerEdits Edits, int Unchanged);

/// <summary>Which of a layer's records that have no local feature in that layer are deleted.</summary>
/// <param name="DeleteMissing">All: every such record, and duplicate records of a uid.</param>
/// <param name="MovedAway">Uids whose feature now goes to another layer: their records here are always deleted.</param>
internal sealed record DeletePolicy(bool DeleteMissing, IReadOnlySet<Guid> MovedAway)
{
    public static DeletePolicy None { get; } = new(false, new HashSet<Guid>());

    public static DeletePolicy All { get; } = new(true, new HashSet<Guid>());

    /// <summary>Uids whose records are never deleted (see <see cref="SyncRequest.KeepUids"/>).</summary>
    public IReadOnlySet<Guid> Keep { get; init; } = new HashSet<Guid>();

    public bool DeletesRecordOf(Guid uid) => !Keep.Contains(uid) && (DeleteMissing || MovedAway.Contains(uid));
}

/// <summary>
/// Compares a layer's local features with its records by uid:
/// <list type="bullet">
/// <item>no record → add;</item>
/// <item>record with a different content hash → update (on the record with the lowest object id);</item>
/// <item>same content hash → unchanged;</item>
/// <item>records without a local feature → delete as the <see cref="DeletePolicy"/> says, never those it keeps;
/// duplicate records of a uid → delete only with <see cref="DeletePolicy.DeleteMissing"/>.</item>
/// </list>
/// </summary>
internal static class SyncPlanner
{
    public static SyncPlan Plan(
        IReadOnlyList<EntityFeature> local, IReadOnlyList<RemoteRecord> remote, DeletePolicy deletes, string objectIdField)
    {
        var remoteByUid = remote
            .GroupBy(record => record.Uid)
            .ToDictionary(group => group.Key, group => group.OrderBy(record => record.ObjectId).ToList());

        var adds = new List<Feature>();
        var updates = new List<Feature>();
        var unchanged = 0;
        foreach (var feature in local.DistinctBy(feature => feature.Uid))
        {
            if (!remoteByUid.TryGetValue(feature.Uid, out var records))
            {
                adds.Add(new Feature(feature.Geometry, feature.ToAttributes()));
            }
            else if (records[0].ContentHash != feature.ContentHash)
            {
                updates.Add(ToUpdate(feature, objectIdField, records[0].ObjectId));
            }
            else
            {
                unchanged++;
            }
        }

        var localUids = local.Select(feature => feature.Uid).ToHashSet();
        List<long> deletedIds = [.. remoteByUid.SelectMany(entry => RecordsToDelete(entry, localUids, deletes))];
        return new SyncPlan(new LayerEdits { Adds = adds, Updates = updates, Deletes = deletedIds }, unchanged);
    }

    /// <summary>An update needs the record's object id among the attributes.</summary>
    private static Feature ToUpdate(EntityFeature feature, string objectIdField, long objectId)
    {
        var attributes = new Dictionary<string, object?>(feature.ToAttributes()) { [objectIdField] = objectId };
        return new Feature(feature.Geometry, attributes);
    }

    private static IEnumerable<long> RecordsToDelete(
        KeyValuePair<Guid, List<RemoteRecord>> entry, HashSet<Guid> localUids, DeletePolicy deletes)
    {
        IEnumerable<RemoteRecord> records = localUids.Contains(entry.Key)
            ? (deletes.DeleteMissing ? entry.Value.Skip(1) : [])     // duplicates; the first one is kept and updated
            : (deletes.DeletesRecordOf(entry.Key) ? entry.Value : []); // not in the drawing, or moved to another layer
        return records.Select(record => record.ObjectId);
    }
}
