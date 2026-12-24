namespace TR.Export.Db.Services;

/// <summary>
/// The drawing or the target layer is not set up for synchronization (e.g. no coordinate system assigned).
/// The message is shown to the user.
/// </summary>
internal sealed class ExportPreconditionException(string message) : Exception(message);
