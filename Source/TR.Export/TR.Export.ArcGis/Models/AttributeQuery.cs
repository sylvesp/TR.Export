namespace TR.Export.ArcGis.Models;

/// <summary>An attribute-only query (no geometry) on a layer, read page by page.</summary>
/// <param name="Where">SQL where clause, e.g. <c>origin = 'a.dwg'</c>. Values must be escaped by the caller.</param>
/// <param name="OutFields">The fields to return.</param>
/// <param name="OrderByField">Gives the pages a stable order; use the object id field.</param>
/// <param name="PageSize">Records per page; at most the layer's maxRecordCount.</param>
public sealed record AttributeQuery(string Where, IReadOnlyList<string> OutFields, string OrderByField, int PageSize);
