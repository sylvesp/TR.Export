using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using Microsoft.Extensions.DependencyInjection;
using TR.Export.Addin.Contracts;
using TR.Export.Addin.Selection;
using TR.Export.Db.Contracts;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace TR.Export.Addin;

public sealed class Commands
{
    /// <summary>
    /// Exports the current selection, or asks "Export [Select/All] &lt;Select&gt;:" (see <see cref="ExportSelection"/>).
    /// Script / LISP use: (command "TREXPORT" "All") exports every allowed entity in model space.
    /// </summary>
    [CommandMethod("TREXPORT", CommandFlags.UsePickSet)]
    public void Export()
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        if (doc is null)
        {
            return;
        }

        var entityFilter = App.Services.GetRequiredService<IExportEntityFilter>();
        var request = ExportSelection.GetRequest(doc.Editor, entityFilter.AllowedEntityTypes);
        if (request is ExportRequest.None)
        {
            doc.Editor.WriteMessage("\nTREXPORT: nothing to export.");
            return;
        }

        doc.Editor.WriteMessage("\nExporting. Press Esc to cancel.");
        var result = RunExport(doc, request);
        doc.Editor.WriteMessage($"\nTREXPORT {result.Status}: {result.Message}");
    }

    /// <summary>
    /// Deletes every record of this drawing from the feature service, after "Delete … [Yes/No] &lt;No&gt;:".
    /// Script / LISP use: (command "TREXPORTDELETE" "Yes").
    /// </summary>
    [CommandMethod("TREXPORTDELETE")]
    public void DeleteExport()
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        if (doc is null)
        {
            return;
        }

        if (!DeleteConfirmation.Confirm(doc))
        {
            doc.Editor.WriteMessage("\nTREXPORTDELETE: nothing deleted.");
            return;
        }

        doc.Editor.WriteMessage("\nDeleting. Press Esc to cancel.");
        var result = RunExport(doc, new ExportRequest.DeleteAll());
        doc.Editor.WriteMessage($"\nTREXPORTDELETE {result.Status}: {result.Message}");
    }

    /// <summary>
    /// Development command: exports the one object with handle <see cref="TestHandle"/> through the export service.
    /// </summary>
    [CommandMethod("TRTEST")]
    public void Test()
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        if (doc is null)
        {
            return;
        }

        var handle = new Handle(Convert.ToInt64(TestHandle, 16));
        if (!doc.Database.TryGetObjectId(handle, out var id) || id.IsErased)
        {
            doc.Editor.WriteMessage($"\nTRTEST: no object with handle {TestHandle} in this drawing.");
            return;
        }

        doc.Editor.WriteMessage($"\nTRTEST: exporting {id.ObjectClass.DxfName} {TestHandle}. Press Esc to cancel.");
        var result = RunExport(doc, new ExportRequest.Selected([id]));
        doc.Editor.WriteMessage($"\nTRTEST {result.Status}: {result.Message}");
    }

    private const string TestHandle = "90a61";

    /// <summary>
    /// Smoke-test command: confirms the add-in is loaded and the Civil 3D API is reachable.
    /// </summary>
    [CommandMethod("TREXPORTINFO")]
    public void ExportInfo()
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        if (doc is null)
        {
            return;
        }

        var summaryService = App.Services.GetRequiredService<IDrawingSummaryService>();
        doc.Editor.WriteMessage("\n" + summaryService.GetSummary(doc));
    }

    private static ExportResult RunExport(Document doc, ExportRequest request) => ExportRunner.Run(doc, request);
}
