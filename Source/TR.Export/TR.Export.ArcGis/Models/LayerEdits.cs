namespace TR.Export.ArcGis.Models;

/// <summary>The edits to apply to one feature layer.</summary>
public sealed record LayerEdits
{
    public IReadOnlyList<Feature> Adds { get; init; } = [];

    public IReadOnlyList<Feature> Updates { get; init; } = [];

    /// <summary>Object ids of the features to delete.</summary>
    public IReadOnlyList<long> Deletes { get; init; } = [];

    public int Count => Adds.Count + Updates.Count + Deletes.Count;
}
