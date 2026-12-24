namespace TR.Export.ArcGis.Models;

/// <summary>
/// An ArcGIS feature: a geometry and its attribute values keyed by field name.
/// For updates, the attributes must contain the layer's object id field.
/// </summary>
public sealed record Feature(Geometry? Geometry, IReadOnlyDictionary<string, object?> Attributes);
