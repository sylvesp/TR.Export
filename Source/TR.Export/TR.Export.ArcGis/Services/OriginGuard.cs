using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Services;

/// <summary>
/// Makes sure a synchronization only ever touches the records of its own drawing (origin). Updates and deletes go
/// by object id, so every object id sent must come from a record read for that origin. These checks back up the
/// query filter and <see cref="RemoteRecordReader"/>; they throw before anything is written.
/// </summary>
internal static class OriginGuard
{
    /// <summary>The origin is set, and every feature to write belongs to it.</summary>
    public static void EnsureRequestIsOneOrigin(SyncRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Origin))
        {
            throw new OriginSafetyException("The origin (drawing name) is empty; nothing was sent.");
        }

        var foreign = request.Features.FirstOrDefault(feature => !string.Equals(feature.Origin, request.Origin, StringComparison.Ordinal));
        if (foreign is not null)
        {
            throw new OriginSafetyException(
                $"Feature {foreign.Uid} has origin '{foreign.Origin}', not '{request.Origin}'; nothing was sent.");
        }
    }

    /// <summary>Every update and delete targets one of <paramref name="ownRecords"/>, all read for this origin.</summary>
    public static void EnsureOnlyOwnRecords(LayerEdits edits, IReadOnlyList<RemoteRecord> ownRecords, string objectIdField)
    {
        var ownIds = ownRecords.Select(record => record.ObjectId).ToHashSet();
        var targets = edits.Deletes.Concat(edits.Updates.Select(update => ObjectIdOf(update, objectIdField)));

        var foreign = targets.Where(objectId => !ownIds.Contains(objectId)).ToList();
        if (foreign.Count > 0)
        {
            throw new OriginSafetyException(
                $"Edits target object ids that are not records of this drawing ({string.Join(", ", foreign)}); nothing was sent.");
        }
    }

    /// <summary>-1 (never a real object id) when the update has none, so the check above rejects it.</summary>
    private static long ObjectIdOf(Feature update, string objectIdField) =>
        update.Attributes.TryGetValue(objectIdField, out var value) && value is long objectId ? objectId : -1;
}
