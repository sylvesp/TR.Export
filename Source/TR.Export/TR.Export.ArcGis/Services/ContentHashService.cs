using System.Security.Cryptography;
using TR.Export.ArcGis.Contracts;
using TR.Export.ArcGis.Models;

namespace TR.Export.ArcGis.Services;

/// <summary>
/// SHA-256 of the feature's canonical form (see <see cref="CanonicalFeatureWriter"/>), truncated to 128 bits:
/// 32 lowercase hex characters.
/// </summary>
internal sealed class ContentHashService : IContentHashService
{
    private const int HashBytes = EntityFeature.ContentHashMaxLength / 2;

    public string ComputeHash(EntityFeature feature)
    {
        ArgumentNullException.ThrowIfNull(feature);

        var hash = SHA256.HashData(CanonicalFeatureWriter.Write(feature));
        return Convert.ToHexStringLower(hash, 0, HashBytes);
    }
}
