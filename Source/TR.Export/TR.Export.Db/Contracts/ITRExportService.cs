using Autodesk.AutoCAD.DatabaseServices;

namespace TR.Export.Db.Contracts;

public interface ITRExportService
{
    /// <summary>
    /// Exports the given entities. Entities of a type <see cref="IExportEntityFilter"/> does not allow are skipped;
    /// the result message gives their number.
    /// The entities must be open in the caller's transaction, and this method must be called inside it.
    /// </summary>
    /// <param name="entities">The entities to export.</param>
    /// <param name="cancellationToken">Cancels the export; the result then has status <see cref="ExportStatus.Cancel"/>.</param>
    ExportResult Execute(IReadOnlyList<Entity> entities, CancellationToken cancellationToken);

    /// <summary>
    /// Exports every allowed entity in the model space of <paramref name="database"/>.
    /// Opens and commits its own transaction; the transaction is rolled back unless the result is Ok.
    /// </summary>
    /// <param name="database">The drawing to export from.</param>
    /// <param name="cancellationToken">Cancels the export; the result then has status <see cref="ExportStatus.Cancel"/>.</param>
    ExportResult ExecuteAll(Database database, CancellationToken cancellationToken);
}
