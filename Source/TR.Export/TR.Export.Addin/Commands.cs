using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TR.Export.Addin.Cancellation;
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

    private static ExportResult RunExport(Document doc, ExportRequest request)
    {
        ITRExportService exportService;
        try
        {
            exportService = App.Services.GetRequiredService<ITRExportService>();
        }
        catch (OptionsValidationException exception)
        {
            // Creating the service validates the feature service settings (ServiceUrl, the three layer names).
            return ExportResult.Fail($"Check {AddinSettings.FileName}: {exception.Message}");
        }

        using var escape = new EscapeCancellation();

        return request is ExportRequest.Selected selected
            ? ExportSelected(exportService, doc.Database, selected.Ids, escape.Token)
            : exportService.ExecuteAll(doc.Database, escape.Token);
    }

    /// <summary>
    /// Opens the entities in one transaction and passes them to the export service.
    /// The transaction is committed only when the export succeeds; otherwise it is rolled back.
    /// </summary>
    private static ExportResult ExportSelected(
        ITRExportService exportService, Database database, ObjectId[] ids, CancellationToken cancellationToken)
    {
        using var transaction = database.TransactionManager.StartTransaction();
        var entities = ids
            .Select(id => (Entity)transaction.GetObject(id, OpenMode.ForRead))
            .ToList();

        var result = exportService.Execute(entities, cancellationToken);
        if (result.Status == ExportStatus.Ok)
        {
            transaction.Commit();
        }

        return result;
    }
}
