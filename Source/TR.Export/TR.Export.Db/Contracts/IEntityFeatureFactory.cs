using Autodesk.AutoCAD.DatabaseServices;
using TR.Export.ArcGis.Models;

namespace TR.Export.Db.Contracts;

/// <summary>Builds the model sent to ArcGIS for a CAD entity.</summary>
public interface IEntityFeatureFactory
{
    /// <summary>
    /// Creates the feature for <paramref name="entity"/>: attributes, geometry (through <see cref="IGeometryFactory"/>)
    /// and content hash. Must be called inside a transaction: resolving ByLayer opens the entity's layer.
    /// </summary>
    /// <param name="context">The drawing's geometry settings and projection; create once per run.</param>
    EntityFeature Create(Entity entity, GeometryContext context);
}
