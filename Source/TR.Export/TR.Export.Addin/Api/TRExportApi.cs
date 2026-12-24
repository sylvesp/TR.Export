using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.EditorInput;
using Symetri.Contracts.Desktop.ProductApi;
using TR.Export.Addin.Selection;
using TR.Export.API.Contracts;
using TR.Export.API.Models;
using TR.Export.Db.Contracts;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace TR.Export.Addin.Api;

/// <summary>
/// The add-in's implementation of <see cref="ITRExportApi"/>. Expected failures (no drawing, nothing selected, export
/// failed) are answers, not exceptions, as the API promises.
/// </summary>
internal sealed class TRExportApi : ITRExportApi
{
    /// <summary>
    /// Exports the active drawing's current selection (pickfirst), like TREXPORT with objects selected: the same
    /// export runner, so Esc cancels and nothing is deleted from the feature service.
    /// </summary>
    public SymetriApiResult<SyncReport> ExportSelection()
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        if (doc is null)
        {
            return SymetriApiResult.Failed<SyncReport>("No drawing is open.");
        }

        var selection = doc.Editor.SelectImplied();
        if (selection.Status != PromptStatus.OK || selection.Value.Count == 0)
        {
            return SymetriApiResult.Failed<SyncReport>(
                "Nothing is selected. Select the entities to export in the drawing first.");
        }

        // A command locks the document itself; an API call may come from outside one. Locks nest, so this is safe
        // either way. Needed because the export opens a transaction and explodes block references temporarily.
        using var documentLock = doc.LockDocument();
        var result = ExportRunner.Run(doc, new ExportRequest.Selected(selection.Value.GetObjectIds()));
        return ToApiResult(result, doc);
    }

    /// <summary>
    /// Replaces the active drawing's selection (pickfirst) with up to <paramref name="numEntities"/> random
    /// polylines from model space, ready for <see cref="ExportSelection"/>.
    /// </summary>
    public SymetriApiResult SelectEntities(int numEntities)
    {
        if (numEntities <= 0)
        {
            return SymetriApiResult.Failed($"{nameof(numEntities)} must be at least 1; it was {numEntities}.");
        }

        var doc = Application.DocumentManager.MdiActiveDocument;
        if (doc is null)
        {
            return SymetriApiResult.Failed("No drawing is open.");
        }

        var ids = RandomPolylineSelection.Pick(doc.Database, numEntities);
        if (ids.Length == 0)
        {
            return SymetriApiResult.Empty("Model space has no polylines; nothing was selected.");
        }

        doc.Editor.SetImpliedSelection(ids);
        return SymetriApiResult.Success(SelectedMessage(ids.Length, numEntities));
    }

    private static string SelectedMessage(int selected, int requested) =>
        selected < requested
            ? $"Selected {selected} polylines: all that model space has ({requested} requested)."
            : $"Selected {selected} random polylines.";

    private static SymetriApiResult<SyncReport> ToApiResult(ExportResult result, Document doc) => result.Status switch
    {
        ExportStatus.Ok => SymetriApiResult.Success(ToReport(result.Counts, doc), result.Message),
        ExportStatus.Cancel => SymetriApiResult.Cancelled<SyncReport>(result.Message),
        _ => SymetriApiResult.Failed<SyncReport>(result.Message),
    };

    /// <summary>All counts 0 when nothing was synchronized (e.g. "Nothing to synchronize.").</summary>
    private static SyncReport ToReport(ExportCounts? counts, Document doc)
    {
        var drawingName = System.IO.Path.GetFileName(doc.Database.Filename);
        return counts is null
            ? new SyncReport(drawingName, 0, 0, 0, 0, 0, 0)
            : new SyncReport(
                drawingName, counts.Added, counts.Updated, counts.Unchanged, counts.Deleted, counts.Skipped, counts.Rejected);
    }
}
