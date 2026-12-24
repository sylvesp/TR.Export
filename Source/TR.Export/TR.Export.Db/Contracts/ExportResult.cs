namespace TR.Export.Db.Contracts;

/// <summary>
/// Result of an export operation: a status, a message for the caller, and the counts when a synchronization ran.
/// AutoCAD has no headless equivalent; <c>Autodesk.AutoCAD.EditorInput.PromptStatus</c> describes
/// command-line prompts and lives in accoremgd, which this layer does not reference.
/// </summary>
public sealed record ExportResult(ExportStatus Status, string Message)
{
    /// <summary>What the synchronization did; null when it did not run (e.g. drawing not saved, cancelled, error).</summary>
    public ExportCounts? Counts { get; init; }

    /// <summary>
    /// Entities that failed while the export went on with the others; the status is still Ok then. Empty when none
    /// failed or the synchronization did not run.
    /// </summary>
    public IReadOnlyList<FailedEntity> Failures { get; init; } = [];

    public static ExportResult Ok(string message = "") => new(ExportStatus.Ok, message);

    public static ExportResult Cancel(string message = "") => new(ExportStatus.Cancel, message);

    public static ExportResult Fail(string message) => new(ExportStatus.Fail, message);
}

/// <summary>What a synchronization did.</summary>
/// <param name="Added">Features added to the feature service.</param>
/// <param name="Updated">Features updated because their content changed.</param>
/// <param name="Unchanged">Features already up to date.</param>
/// <param name="Deleted">Records deleted from the feature service.</param>
/// <param name="Rejected">Edits the feature service rejected; the counts above include them.</param>
/// <param name="Skipped">Entities skipped because their type is not exportable.</param>
public sealed record ExportCounts(int Added, int Updated, int Unchanged, int Deleted, int Rejected, int Skipped = 0);
