namespace TR.Export.ArcGis.Services;

/// <summary>Builds SQL where clauses for ArcGIS queries.</summary>
internal static class WhereClause
{
    /// <summary><c>field = 'value'</c>, with single quotes in the value doubled.</summary>
    public static string FieldEquals(string field, string value) =>
        $"{field} = '{value.Replace("'", "''", StringComparison.Ordinal)}'";
}
