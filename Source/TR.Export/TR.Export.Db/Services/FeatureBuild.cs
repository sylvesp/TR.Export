using Autodesk.AutoCAD.DatabaseServices;
using TR.Export.ArcGis.Models;
using TR.Export.Db.Contracts;

namespace TR.Export.Db.Services;

/// <summary>The features built in one run, and the entities whose feature could not be built.</summary>
internal sealed class FeatureBuild
{
    public List<EntityFeature> Features { get; } = [];

    public List<FailedEntity> Failures { get; } = [];

    /// <summary>
    /// The failed entities' uids: they are still in the drawing, so their records must not be deleted as missing.
    /// </summary>
    public HashSet<Guid> FailedUids { get; } = [];

    public void AddFailure(Entity entity, string reason)
    {
        Failures.Add(new FailedEntity(entity.Handle.ToString(), reason));
        FailedUids.Add(EntityUid.Create(DrawingFile.Name(entity.Database), entity.Handle));
    }
}
