namespace TR.Export.ArcGis.Models;

/// <summary>What the client needs to know about a feature layer.</summary>
/// <param name="MaxRecordCount">Page and batch size: the layer's maxRecordCount, or the configured default.</param>
/// <param name="ObjectIdField">Name of the layer's object id field, e.g. OBJECTID.</param>
/// <param name="SpatialReference">The layer's spatial reference (latest wkid preferred), or null when it reports none.</param>
public sealed record LayerInfo(int MaxRecordCount, string ObjectIdField, SpatialReference? SpatialReference);
