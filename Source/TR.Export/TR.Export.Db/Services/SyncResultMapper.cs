using TR.Export.ArcGis.Models;
using TR.Export.Db.Contracts;

namespace TR.Export.Db.Services;

/// <summary>Turns a <see cref="SyncSummary"/> into the export result shown to the user.</summary>
internal static class SyncResultMapper
{
    /// <summary>
    /// Ok with the counts; Fail when the service rejected any edit (count and first error).
    /// Both carry the counts as <see cref="ExportResult.Counts"/>.
    /// </summary>
    public static ExportResult ToExportResult(SyncSummary summary)
    {
        var counts = new ExportCounts(summary.Added, summary.Updated, summary.Unchanged, summary.Deleted, summary.Rejected.Count);
        var text = $"{summary.Added} added, {summary.Updated} updated, {summary.Unchanged} unchanged, {summary.Deleted} deleted.";
        if (summary.Rejected.Count == 0)
        {
            return ExportResult.Ok(text) with { Counts = counts };
        }

        var firstError = summary.Rejected[0].Error;
        return ExportResult.Fail(
            $"{text} {summary.Rejected.Count} edits rejected by the feature service; first: {firstError?.Code} {firstError?.Description}")
            with { Counts = counts };
    }
}
