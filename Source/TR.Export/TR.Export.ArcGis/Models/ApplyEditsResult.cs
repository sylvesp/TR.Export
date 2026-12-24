namespace TR.Export.ArcGis.Models;

/// <summary>Per-feature results of applyEdits, merged over all batches, in the order the edits were given.</summary>
public sealed record ApplyEditsResult(
    IReadOnlyList<EditResult> AddResults,
    IReadOnlyList<EditResult> UpdateResults,
    IReadOnlyList<EditResult> DeleteResults)
{
    public static ApplyEditsResult Empty { get; } = new([], [], []);

    public bool AllSucceeded => AddResults.Concat(UpdateResults).Concat(DeleteResults).All(result => result.Success);

    internal ApplyEditsResult Append(ApplyEditsResult other) => new(
        [.. AddResults, .. other.AddResults],
        [.. UpdateResults, .. other.UpdateResults],
        [.. DeleteResults, .. other.DeleteResults]);
}

/// <summary>Result of one edit. <see cref="Error"/> is set when <see cref="Success"/> is false.</summary>
public sealed record EditResult(long ObjectId, string? GlobalId, bool Success, EditError? Error);

public sealed record EditError(int Code, string? Description);
