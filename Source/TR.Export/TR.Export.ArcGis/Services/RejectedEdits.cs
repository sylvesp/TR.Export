using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Services;

/// <summary>
/// Matches applyEdits results to the edits that were sent: the service answers adds and updates in the order they
/// were given (also over batches, see <see cref="ApplyEditsResult"/>), and every sent feature carries its handle.
/// </summary>
internal static class RejectedEdits
{
    public static List<RejectedEdit> Of(LayerEdits edits, ApplyEditsResult result) =>
    [
        .. Rejected(edits.Adds, result.AddResults),
        .. Rejected(edits.Updates, result.UpdateResults),
        .. result.DeleteResults.Where(IsRejected).Select(edit => new RejectedEdit(null, edit.Error)),
    ];

    private static IEnumerable<RejectedEdit> Rejected(IReadOnlyList<Feature> sent, IReadOnlyList<EditResult> results) =>
        sent.Zip(results)
            .Where(pair => IsRejected(pair.Second))
            .Select(pair => new RejectedEdit(HandleOf(pair.First), pair.Second.Error));

    private static bool IsRejected(EditResult edit) => !edit.Success;

    private static long? HandleOf(Feature feature) =>
        feature.Attributes.TryGetValue(EntityFeature.Fields.Handle, out var value) ? value as long? : null;
}
