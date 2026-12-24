using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Services;

/// <summary>
/// Splits edits into batches of at most <c>batchSize</c> edits: adds first, then updates, then deletes.
/// A batch holds one kind of edit only, which keeps the result order equal to the input order.
/// </summary>
internal static class EditBatcher
{
    public static IReadOnlyList<LayerEdits> Split(LayerEdits edits, int batchSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);

        return
        [
            .. edits.Adds.Chunk(batchSize).Select(adds => new LayerEdits { Adds = adds }),
            .. edits.Updates.Chunk(batchSize).Select(updates => new LayerEdits { Updates = updates }),
            .. edits.Deletes.Chunk(batchSize).Select(deletes => new LayerEdits { Deletes = deletes }),
        ];
    }
}
