namespace TR.Export.Db.Contracts;

/// <summary>
/// Result of an export operation: a status and a message for the caller.
/// AutoCAD has no headless equivalent; <c>Autodesk.AutoCAD.EditorInput.PromptStatus</c> describes
/// command-line prompts and lives in accoremgd, which this layer does not reference.
/// </summary>
public sealed record ExportResult(ExportStatus Status, string Message)
{
    public static ExportResult Ok(string message = "") => new(ExportStatus.Ok, message);

    public static ExportResult Cancel(string message = "") => new(ExportStatus.Cancel, message);

    public static ExportResult Fail(string message) => new(ExportStatus.Fail, message);
}
