using TR.Export.ArcGis.Models;
using TR.Export.ArcGis.Services;

namespace TR.Export.ArcGis.Tests;

public class OriginGuardTests
{
    private const string ObjectIdField = "OBJECTID";

    private static readonly RemoteRecord[] OwnRecords = [new(1, Guid.NewGuid(), "hash"), new(2, Guid.NewGuid(), "hash")];

    [Fact]
    public void EnsureOnlyOwnRecords_Accepts_EditsOfOwnRecords()
    {
        var edits = new LayerEdits { Deletes = [1], Updates = [Update(2)] };

        OriginGuard.EnsureOnlyOwnRecords(edits, OwnRecords, ObjectIdField);
    }

    [Fact]
    public void EnsureOnlyOwnRecords_Throws_ForADeleteOfAnotherRecord()
    {
        var edits = new LayerEdits { Deletes = [1, 99] };

        Assert.Throws<OriginSafetyException>(() => OriginGuard.EnsureOnlyOwnRecords(edits, OwnRecords, ObjectIdField));
    }

    [Fact]
    public void EnsureOnlyOwnRecords_Throws_ForAnUpdateOfAnotherRecord()
    {
        var edits = new LayerEdits { Updates = [Update(99)] };

        Assert.Throws<OriginSafetyException>(() => OriginGuard.EnsureOnlyOwnRecords(edits, OwnRecords, ObjectIdField));
    }

    [Fact]
    public void EnsureOnlyOwnRecords_Throws_ForAnUpdateWithoutObjectId()
    {
        var edits = new LayerEdits { Updates = [new Feature(null, new Dictionary<string, object?>())] };

        Assert.Throws<OriginSafetyException>(() => OriginGuard.EnsureOnlyOwnRecords(edits, OwnRecords, ObjectIdField));
    }

    private static Feature Update(long objectId) => new(null, new Dictionary<string, object?> { [ObjectIdField] = objectId });
}
