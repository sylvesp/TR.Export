using TR.Export.ArcGis.Models;
using TR.Export.ArcGis.Services;
using TR.Export.ArcGis.Tests.TestSupport;

namespace TR.Export.ArcGis.Tests;

public class SyncPlannerTests
{
    private const string ObjectIdField = "OBJECTID";

    private static readonly Guid UidA = Guid.NewGuid();
    private static readonly Guid UidB = Guid.NewGuid();

    [Fact]
    public void Plan_AddsFeature_WhenLayerHasNoRecordForIt()
    {
        var plan = SyncPlanner.Plan([TestFeatures.Create(UidA)], [], DeletePolicy.None, ObjectIdField);

        Assert.Single(plan.Edits.Adds);
        Assert.Equal(0, plan.Unchanged);
    }

    [Fact]
    public void Plan_UpdatesRecord_WhenContentHashChanged()
    {
        RemoteRecord[] remote = [new(7, UidA, "old")];

        var plan = SyncPlanner.Plan([TestFeatures.Create(UidA, "new")], remote, DeletePolicy.None, ObjectIdField);

        var update = Assert.Single(plan.Edits.Updates);
        Assert.Equal(7L, update.Attributes[ObjectIdField]);
        Assert.Empty(plan.Edits.Adds);
    }

    [Fact]
    public void Plan_LeavesFeatureUnchanged_WhenContentHashIsEqual()
    {
        RemoteRecord[] remote = [new(7, UidA, "hash")];

        var plan = SyncPlanner.Plan([TestFeatures.Create(UidA, "hash")], remote, DeletePolicy.None, ObjectIdField);

        Assert.Equal(0, plan.Edits.Count);
        Assert.Equal(1, plan.Unchanged);
    }

    [Fact]
    public void Plan_DeletesNothing_WhenDeleteMissingIsFalse()
    {
        RemoteRecord[] remote = [new(7, UidA, "hash"), new(8, UidA, "hash"), new(9, UidB, "hash")];

        var plan = SyncPlanner.Plan([TestFeatures.Create(UidA)], remote, DeletePolicy.None, ObjectIdField);

        Assert.Empty(plan.Edits.Deletes);
    }

    [Fact]
    public void Plan_DeletesRecordOfFeatureMovedToAnotherLayer_WithoutDeleteMissing()
    {
        RemoteRecord[] remote = [new(7, UidA, "hash"), new(9, UidB, "hash")];
        var deletes = new DeletePolicy(DeleteMissing: false, MovedAway: new HashSet<Guid> { UidA });

        var plan = SyncPlanner.Plan([], remote, deletes, ObjectIdField);

        Assert.Equal([7L], plan.Edits.Deletes); // UidB is not in this run's features: kept
    }

    [Fact]
    public void Plan_KeepsRecordsOfKeptUids_WhenDeleteMissingIsTrue()
    {
        RemoteRecord[] remote = [new(7, UidA, "hash"), new(9, UidB, "hash")];
        var deletes = DeletePolicy.All with { Keep = new HashSet<Guid> { UidA } };

        var plan = SyncPlanner.Plan([], remote, deletes, ObjectIdField);

        Assert.Equal([9L], plan.Edits.Deletes); // UidA's entity is still in the drawing; its feature just failed
    }

    [Fact]
    public void Plan_DeletesMissingAndDuplicateRecords_WhenDeleteMissingIsTrue()
    {
        RemoteRecord[] remote = [new(8, UidA, "hash"), new(7, UidA, "hash"), new(9, UidB, "hash")];

        var plan = SyncPlanner.Plan([TestFeatures.Create(UidA)], remote, DeletePolicy.All, ObjectIdField);

        // 8: duplicate of UidA (7 has the lowest object id and is kept); 9: UidB is no longer in the drawing.
        Assert.Equal([8L, 9L], plan.Edits.Deletes.Order());
    }
}
