using TR.Export.ArcGis.Services;

namespace TR.Export.ArcGis.Tests;

public class WhereClauseTests
{
    [Theory]
    [InlineData("a.dwg", "origin = 'a.dwg'")]
    [InlineData("O'Brien's.dwg", "origin = 'O''Brien''s.dwg'")]
    public void FieldEquals_QuotesAndEscapesValue(string value, string expected) =>
        Assert.Equal(expected, WhereClause.FieldEquals("origin", value));
}
