using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TR.Export.Addin.Cancellation;
using TR.Export.Addin.Selection;
using TR.Export.Db.Contracts;

namespace TR.Export.Addin;

/// <summary>
/// Runs an export request through the export service, with Esc cancellation. Shared by the commands and the API,
/// so both behave the same. Call on AutoCAD's main thread with the document locked (a command locks it itself).
/// </summary>
internal static class ExportRunner
{
    public static ExportResult Run(Document doc, ExportRequest request)
    {
        ITRExportService exportService;
        try
        {
            exportService = App.Services.GetRequiredService<ITRExportService>();
        }
        catch (OptionsValidationException exception)
        {
            // Creating the service validates the feature service settings (ServiceUrl, the layer names).
            return ExportResult.Fail($"Check {AddinSettings.FileName}: {exception.Message}");
        }

        using var escape = new EscapeCancellation();

        return request switch
        {
            ExportRequest.Selected selected => ExportSelected(exportService, doc.Database, selected.Ids, escape.Token),
            ExportRequest.All => exportService.ExecuteAll(doc.Database, escape.Token),
            ExportRequest.DeleteAll => exportService.DeleteAll(doc.Database, escape.Token),
            _ => ExportResult.Ok("Nothing to synchronize."),
        };
    }

    /// <summary>
    /// Opens the entities in one transaction and passes them to the export service.
    /// The transaction is committed only when the export ran (Ok, also with failed entities); otherwise it is rolled back.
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
