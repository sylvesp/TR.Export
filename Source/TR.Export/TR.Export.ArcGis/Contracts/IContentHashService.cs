using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Contracts;

/// <summary>Computes the content hash that tells the synchronization whether a feature changed.</summary>
public interface IContentHashService
{
    /// <summary>
    /// Hash of the feature's attributes (all but content_hash itself) and geometry,
    /// at most <see cref="EntityFeature.ContentHashMaxLength"/> characters.
    /// Equal content gives an equal hash on every run and machine.
    /// </summary>
    string ComputeHash(EntityFeature feature);
}
