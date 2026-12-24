using TR.Export.ArcGis.Models;
using TR.Export.ArcGis.Services;
using TR.Export.ArcGis.Tests.TestSupport;

namespace TR.Export.ArcGis.Tests;

public class FeatureSyncServiceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SynchronizeAsync_ReadsAllLayersBeforeWriting()
    {
        RemoteRecord[] remote = [.. Enumerable.Range(1, 5).Select(i => new RemoteRecord(i, Guid.NewGuid(), "hash"))];
        var layer = new FakeFeatureLayer(remote, maxRecordCount: 2);

        await layer.SyncService.SynchronizeAsync(new SyncRequest("test.dwg", [], DeleteMissing: true), Ct);

        // Service, the 3 layers, their queries (3 pages for lines); then the 5 deletes from lines in batches of 2.
        Assert.Equal(
            [
                "GET ", "GET /0", "GET /1", "GET /2",
                "POST /0/query", "POST /1/query", "POST /1/query", "POST /1/query", "POST /2/query",
                "GET /1", "POST /1/applyEdits", "POST /1/applyEdits", "POST /1/applyEdits",
            ],
            layer.RequestLines);
    }

    [Fact]
    public async Task SynchronizeAsync_AddsUpdatesDeletesAndCountsUnchanged()
    {
        var (changed, same, gone, added) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var layer = new FakeFeatureLayer([new(1, changed, "old"), new(2, same, "hash"), new(3, gone, "hash")]);
        EntityFeature[] local = [TestFeatures.Create(changed, "new"), TestFeatures.Create(same), TestFeatures.Create(added)];

        var summary = await layer.SyncService.SynchronizeAsync(new SyncRequest("test.dwg", local, DeleteMissing: true), Ct);

        Assert.Equal((1, 1, 1, 1), (summary.Added, summary.Updated, summary.Unchanged, summary.Deleted));
        Assert.Empty(summary.Rejected);
    }

    [Fact]
    public async Task SynchronizeAsync_SendsPolygonsToThePolygonsLayer()
    {
        var layer = new FakeFeatureLayer([]);
        EntityFeature[] local = [TestFeatures.Create(Guid.NewGuid(), geometry: TestFeatures.Square)];

        await layer.SyncService.SynchronizeAsync(new SyncRequest("test.dwg", local, DeleteMissing: false), Ct);

        Assert.Equal(["POST /2/applyEdits"], ApplyEditsLines(layer));
    }

    [Fact]
    public async Task SynchronizeAsync_MovesFeatureToItsNewLayer_EvenWithoutDeleteMissing()
    {
        var uid = Guid.NewGuid();
        var layer = new FakeFeatureLayer([new(1, uid, "hash")]); // was a line
        EntityFeature[] local = [TestFeatures.Create(uid, geometry: TestFeatures.Square)]; // now a polygon

        var summary = await layer.SyncService.SynchronizeAsync(new SyncRequest("test.dwg", local, DeleteMissing: false), Ct);

        Assert.Equal((1, 1), (summary.Added, summary.Deleted));
        Assert.Equal(["POST /1/applyEdits", "POST /2/applyEdits"], ApplyEditsLines(layer));
    }

    [Fact]
    public async Task SynchronizeAsync_ReportsTheHandlesOfRejectedAdds_AndKeepsGoing()
    {
        var layer = new FakeFeatureLayer([], linesOnly: true) { RejectedAdds = new HashSet<int> { 1 } };
        EntityFeature[] local = [.. new long[] { 10, 11, 12 }.Select(handle => TestFeatures.Create(Guid.NewGuid()) with { Handle = handle })];

        var summary = await layer.SyncService.SynchronizeAsync(new SyncRequest("test.dwg", local, DeleteMissing: false), Ct);

        Assert.Equal(3, summary.Added);
        Assert.Equal([11L], summary.Rejected.Select(edit => edit.Handle));
        Assert.Equal(1000, summary.Rejected[0].Error?.Code);
    }

    [Fact]
    public async Task SynchronizeAsync_NeverDeletesKeptUids_EvenWithDeleteMissing()
    {
        var (kept, gone) = (Guid.NewGuid(), Guid.NewGuid());
        var layer = new FakeFeatureLayer([new(1, kept, "hash"), new(2, gone, "hash")], linesOnly: true);
        var request = new SyncRequest("test.dwg", [], DeleteMissing: true) { KeepUids = new HashSet<Guid> { kept } };

        var summary = await layer.SyncService.SynchronizeAsync(request, Ct);

        Assert.Equal(1, summary.Deleted);
        Assert.Equal("2", FeatureServiceStub.FormValue(layer.Handler.ApplyEditsRequests.Single().Body, "deletes"));
    }

    [Fact]
    public async Task SynchronizeAsync_NeverDeletesRecordsOfAnotherOrigin_EvenWhenTheServerReturnsThem()
    {
        var layer = new FakeFeatureLayer([new(1, Guid.NewGuid(), "hash")], linesOnly: true)
        {
            ForeignLineRecords = [(new(2, Guid.NewGuid(), "hash"), "TEST.dwg"), (new(3, Guid.NewGuid(), "hash"), "other.dwg")],
        };

        var summary = await layer.SyncService.SynchronizeAsync(new SyncRequest(FakeFeatureLayer.Origin, [], DeleteMissing: true), Ct);

        Assert.Equal(1, summary.Deleted);
        Assert.Equal("1", FeatureServiceStub.FormValue(layer.Handler.ApplyEditsRequests.Single().Body, "deletes"));
    }

    [Fact]
    public async Task SynchronizeAsync_NeverUpdatesRecordsOfAnotherOrigin()
    {
        var uid = Guid.NewGuid();
        var layer = new FakeFeatureLayer([], linesOnly: true) { ForeignLineRecords = [(new(2, uid, "old"), "other.dwg")] };

        var summary = await layer.SyncService.SynchronizeAsync(
            new SyncRequest(FakeFeatureLayer.Origin, [TestFeatures.Create(uid, "new")], DeleteMissing: true), Ct);

        Assert.Equal((1, 0, 0), (summary.Added, summary.Updated, summary.Deleted)); // added as ours; record 2 untouched
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task SynchronizeAsync_Throws_BeforeAnyRequest_WhenOriginIsEmpty(string origin)
    {
        var layer = new FakeFeatureLayer([new(1, Guid.NewGuid(), "hash")]);

        await Assert.ThrowsAsync<OriginSafetyException>(
            () => layer.SyncService.SynchronizeAsync(new SyncRequest(origin, [], DeleteMissing: true), Ct));
        Assert.Empty(layer.Handler.Requests);
    }

    [Fact]
    public async Task SynchronizeAsync_Throws_BeforeAnyRequest_WhenAFeatureHasAnotherOrigin()
    {
        var layer = new FakeFeatureLayer([]);
        EntityFeature[] local = [TestFeatures.Create(Guid.NewGuid()) with { Origin = "other.dwg" }];

        await Assert.ThrowsAsync<OriginSafetyException>(
            () => layer.SyncService.SynchronizeAsync(new SyncRequest(FakeFeatureLayer.Origin, local, DeleteMissing: true), Ct));
        Assert.Empty(layer.Handler.Requests);
    }

    [Fact]
    public async Task SynchronizeAsync_UsesOnlyTheLinesLayer_WhenOthersAreNotConfigured()
    {
        var layer = new FakeFeatureLayer([new(1, Guid.NewGuid(), "hash")], linesOnly: true);
        EntityFeature[] local = [TestFeatures.Create(Guid.NewGuid())];

        await layer.SyncService.SynchronizeAsync(new SyncRequest("test.dwg", local, DeleteMissing: true), Ct);

        Assert.Equal(["GET ", "GET /1", "POST /1/query", "GET /1", "POST /1/applyEdits"], layer.RequestLines);
    }

    [Fact]
    public async Task SynchronizeAsync_Throws_BeforeAnyRequest_WhenPolygonsLayerIsNotConfigured()
    {
        var layer = new FakeFeatureLayer([], linesOnly: true);
        EntityFeature[] local = [TestFeatures.Create(Guid.NewGuid(), geometry: TestFeatures.Square)];

        await Assert.ThrowsAsync<FeatureServiceException>(
            () => layer.SyncService.SynchronizeAsync(new SyncRequest("test.dwg", local, DeleteMissing: false), Ct));
        Assert.Empty(layer.Handler.Requests);
    }

    [Fact]
    public async Task GetSpatialReferenceAsync_IgnoresLayersThatAreNotConfigured()
    {
        var layer = new FakeFeatureLayer([], linesOnly: true) { Wkids = [null, 2056, 3857] };

        Assert.Equal(new SpatialReference(2056), await layer.SyncService.GetSpatialReferenceAsync(Ct));
    }

    [Fact]
    public async Task SynchronizeAsync_QueriesOnlyTheOrigin_WithEscapedQuotes()
    {
        var layer = new FakeFeatureLayer([]);

        await layer.SyncService.SynchronizeAsync(new SyncRequest("O'Brien.dwg", [], DeleteMissing: false), Ct);

        var queries = layer.Handler.Requests.Where(request => request.Uri.AbsolutePath.EndsWith("/query", StringComparison.Ordinal));
        Assert.All(queries, query => Assert.Equal("origin = 'O''Brien.dwg'", FeatureServiceStub.FormValue(query.Body, "where")));
    }

    [Fact]
    public async Task SynchronizeAsync_SendsNoEdits_WhenEverythingIsUnchanged()
    {
        var uid = Guid.NewGuid();
        var layer = new FakeFeatureLayer([new(1, uid, "hash")]);

        await layer.SyncService.SynchronizeAsync(new SyncRequest("test.dwg", [TestFeatures.Create(uid)], DeleteMissing: true), Ct);

        Assert.Empty(layer.Handler.ApplyEditsRequests);
    }

    [Fact]
    public async Task SynchronizeAsync_Throws_ForFeatureWithoutGeometry()
    {
        var layer = new FakeFeatureLayer([]);
        EntityFeature[] local = [TestFeatures.Create(Guid.NewGuid()) with { Geometry = null }];

        await Assert.ThrowsAsync<NotSupportedException>(
            () => layer.SyncService.SynchronizeAsync(new SyncRequest("test.dwg", local, DeleteMissing: false), Ct));
    }

    [Fact]
    public async Task GetSpatialReferenceAsync_ReturnsTheSharedSpatialReference()
    {
        var layer = new FakeFeatureLayer([]) { Wkids = [2056, 2056, 2056] };

        Assert.Equal(new SpatialReference(2056), await layer.SyncService.GetSpatialReferenceAsync(Ct));
    }

    [Fact]
    public async Task GetSpatialReferenceAsync_Throws_WhenALayerReportsNone()
    {
        var layer = new FakeFeatureLayer([]) { Wkids = [2056, null, 2056] };

        await Assert.ThrowsAsync<FeatureServiceException>(() => layer.SyncService.GetSpatialReferenceAsync(Ct));
    }

    [Fact]
    public async Task GetSpatialReferenceAsync_Throws_WhenLayersDiffer()
    {
        var layer = new FakeFeatureLayer([]) { Wkids = [2056, 2056, 3857] };

        await Assert.ThrowsAsync<FeatureServiceException>(() => layer.SyncService.GetSpatialReferenceAsync(Ct));
    }

    private static List<string> ApplyEditsLines(FakeFeatureLayer layer) =>
        [.. layer.RequestLines.Where(line => line.EndsWith("/applyEdits", StringComparison.Ordinal))];
}
