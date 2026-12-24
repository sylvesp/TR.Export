using Autodesk.AutoCAD.DatabaseServices;
using TR.Export.ArcGis.Models;
using TR.Export.Db.Contracts;

namespace TR.Export.Db.Services;

/// <summary>Turns a <see cref="SyncSummary"/> into the export result shown to the user.</summary>
internal static class SyncResultMapper
{
    /// <summary>At most this many handles are listed in the message; <see cref="ExportResult.Failures"/> has all.</summary>
    private const int HandlesInMessage = 10;

    /// <summary>
    /// Ok with the counts, also when entities failed: the others were exported. The failures are the entities whose
    /// feature could not be built (<paramref name="buildFailures"/>) and those whose edit the service rejected.
    /// </summary>
    public static ExportResult ToExportResult(SyncSummary summary, IReadOnlyList<FailedEntity> buildFailures)
    {
        var counts = new ExportCounts(summary.Added, summary.Updated, summary.Unchanged, summary.Deleted, summary.Rejected.Count);
        List<FailedEntity> failures = [.. buildFailures, .. RejectedEntities(summary.Rejected)];
        var rejectedDeletes = summary.Rejected.Count(edit => edit.Handle is null);

        var text = $"{summary.Added} added, {summary.Updated} updated, {summary.Unchanged} unchanged, {summary.Deleted} deleted."
                   + FailuresText(failures) + RejectedDeletesText(rejectedDeletes);
        return ExportResult.Ok(text) with { Counts = counts, Failures = failures };
    }

    private static IEnumerable<FailedEntity> RejectedEntities(IEnumerable<RejectedEdit> rejected) =>
        rejected.Select(ToFailedEntity).OfType<FailedEntity>();

    /// <summary>Null for a rejected delete: it has no entity.</summary>
    private static FailedEntity? ToFailedEntity(RejectedEdit edit) =>
        edit.Handle is { } handle ? new FailedEntity(new Handle(handle).ToString(), RejectionReason(edit.Error)) : null;

    private static string RejectionReason(EditError? error) =>
        $"Rejected by the feature service: {error?.Code} {error?.Description}".TrimEnd();

    private static string FailuresText(List<FailedEntity> failures)
    {
        if (failures.Count == 0)
        {
            return string.Empty;
        }

        var handles = string.Join(", ", failures.Take(HandlesInMessage).Select(failure => failure.Handle));
        var more = failures.Count > HandlesInMessage ? ", …" : string.Empty;
        return $" {failures.Count} entities failed ({handles}{more}); first: {failures[0].Handle}: {failures[0].Reason}";
    }

    private static string RejectedDeletesText(int count) =>
        count == 0 ? string.Empty : $" {count} deletes rejected by the feature service.";
}
