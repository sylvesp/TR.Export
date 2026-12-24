using TR.Export.ArcGis.Models;

namespace TR.Export.Db.Contracts;

/// <summary>Projects drawing coordinates to the target layer's spatial reference.</summary>
public interface ICoordinateProjection
{
    /// <summary>The spatial reference the projected coordinates are in.</summary>
    SpatialReference Target { get; }

    /// <summary>Projects X and Y; Z is converted to the target's units, its vertical datum is unchanged.</summary>
    Coordinate Project(Coordinate coordinate);
}
