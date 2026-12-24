namespace TR.Export.API.Models;

/// <summary>What a synchronization with the feature service did.</summary>
/// <param name="DrawingName">The synchronized drawing, e.g. "Site.dwg".</param>
/// <param name="Added">Features added to the feature service.</param>
/// <param name="Updated">Features updated because their content changed.</param>
/// <param name="Unchanged">Features already up to date; nothing sent.</param>
/// <param name="Deleted">Records deleted from the feature service.</param>
/// <param name="Skipped">Entities skipped because their type is not exportable.</param>
/// <param name="Rejected">Edits the feature service rejected; the counts above include them.</param>
public sealed record SyncReport(
    string DrawingName, int Added, int Updated, int Unchanged, int Deleted, int Skipped, int Rejected)
{
    /// <summary>
    /// Handles (hexadecimal, as AutoCAD shows them) of the entities that failed while the others were exported: their
    /// feature could not be built, or the feature service rejected it. The result message gives the first reason.
    /// </summary>
    public IReadOnlyList<string> FailedHandles { get; init; } = [];
}
