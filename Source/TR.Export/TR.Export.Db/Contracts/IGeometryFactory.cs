using Autodesk.AutoCAD.DatabaseServices;
using TR.Export.ArcGis.Models;

namespace TR.Export.Db.Contracts;

/// <summary>Creates ArcGIS geometry for entities through the registered <see cref="IGeometryConverter"/>s.</summary>
public interface IGeometryFactory
{
    /// <summary>The entity types a converter is registered for.</summary>
    IReadOnlyList<Type> SupportedEntityTypes { get; }

    /// <exception cref="NotSupportedException">No converter is registered for the entity's type.</exception>
    Geometry Create(Entity entity, GeometryContext context);
}
