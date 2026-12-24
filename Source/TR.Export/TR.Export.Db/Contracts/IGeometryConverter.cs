using Autodesk.AutoCAD.DatabaseServices;
using TR.Export.ArcGis.Models;

namespace TR.Export.Db.Contracts;

/// <summary>
/// Converts one entity type to ArcGIS geometry. To support a new entity type, implement this interface and
/// register it in DbServiceRegistration: the geometry factory and the allowed-type filter pick it up.
/// </summary>
public interface IGeometryConverter
{
    /// <summary>The managed entity type this converter handles (derived types included).</summary>
    Type EntityType { get; }

    /// <summary>
    /// Returns the entity's geometry in world coordinates (drawing units). Curves are densified.
    /// Projection to the layer is done afterwards by the geometry factory.
    /// </summary>
    Geometry Convert(Entity entity, GeometryContext context);
}
