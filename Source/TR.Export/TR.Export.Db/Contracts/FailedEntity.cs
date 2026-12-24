namespace TR.Export.Db.Contracts;

/// <summary>An entity that was not exported while the export went on with the others.</summary>
/// <param name="Handle">The entity's handle, as AutoCAD shows it (hexadecimal, e.g. 90A61).</param>
/// <param name="Reason">Why: the error while building its feature, or the feature service's rejection.</param>
public sealed record FailedEntity(string Handle, string Reason);
