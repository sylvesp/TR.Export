using Symetri.Contracts.Desktop.ProductApi;
using TR.Export.API.Models;

namespace TR.Export.API.Contracts;

/// <summary>Synchronization of the active drawing with the ArcGIS feature service.</summary>
/// <remarks>
/// Obtained from the TR.Export add-in's <see cref="ISymetriApiFactory"/>. Every member must be called on AutoCAD's
/// main thread, like the AutoCAD API it wraps.
/// </remarks>
[AiToolGroup("TR Export")]
public interface ITRExportApi
{
    /// <summary>
    /// Exports the entities currently selected in the active drawing to the ArcGIS feature service: adds new ones,
    /// updates changed ones, and never deletes anything. Entity types that cannot be exported are skipped and counted.
    /// Fails if no drawing is open or nothing is selected. The user can cancel with Esc.
    /// </summary>
    /// <returns>
    /// Success with the drawing name and the added, updated, unchanged, deleted, skipped and rejected counts;
    /// Cancelled when the user pressed Esc (batches already sent stay applied); Failed, with the reason, when no
    /// drawing is open, nothing is selected, the drawing is not saved or has no coordinate system, or the feature
    /// service could not be reached or rejected edits.
    /// </returns>
    [AiTool(Name = "export_selection", ReadOnly = false)]
    SymetriApiResult<SyncReport> ExportSelection();

    /// <summary>
    /// Selects random polylines from model space of the active drawing, replacing the current selection, so they can
    /// be exported with export_selection. Selects fewer when model space has fewer polylines. Changes only the
    /// selection, not the drawing.
    /// </summary>
    /// <param name="numEntities">How many polylines to select at most; at least 1.</param>
    /// <returns>
    /// Success with how many polylines were selected; Empty when model space has no polylines; Failed, with the
    /// reason, when no drawing is open or <paramref name="numEntities"/> is less than 1.
    /// </returns>
    [AiTool(Name = "select_entities", ReadOnly = true)]
    SymetriApiResult SelectEntities(int numEntities);
}
