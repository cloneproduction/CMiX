// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync.Store;
using Xunit;

namespace CMiX.Foundation.Tests.Networking.Sync.Store;

// The test double must behave as the real store. Every test runs against InMemorySyncStore and,
// when a server answers on 127.0.0.1:6379, against RedisSyncStore.
public sealed class SyncStoreContractTests : IClassFixture<RedisFixture>, IAsyncLifetime
{
    private const string InMemory = "InMemory";
    private const string Redis = "Redis";
    private const string SkipReason = "Redis not reachable on 127.0.0.1:6379";

    private readonly RedisFixture _fixture;
    private readonly string _prefix = "cmix:test:" + Guid.NewGuid().ToString("N").Substring(0, 8);
    private readonly List<ISyncStore> _stores = [];
    private InMemorySyncStore _memory;

    public SyncStoreContractTests(RedisFixture fixture) => _fixture = fixture;

    public static IEnumerable<object[]> Stores() => [[InMemory], [Redis]];

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        foreach (var store in _stores)
            await store.DisposeAsync();

        await _fixture.DeleteKeysAsync(_prefix);
    }

    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(5);

    private static byte[] Payload(string text) => Encoding.UTF8.GetBytes(text);

    // A store of the kind that is not connected yet. Two Redis stores share one key prefix,
    // and two in-memory stores are the same instance, so a second store sees the first one.
    private ISyncStore NewStore(string kind)
    {
        Skip.If(kind == Redis && !_fixture.Available, SkipReason);

        ISyncStore store = kind == Redis
            ? new RedisSyncStore(SyncOptions.Defaults with { KeyPrefix = _prefix, PeerName = "test" })
            : _memory ??= new InMemorySyncStore();
        if (!_stores.Contains(store))
            _stores.Add(store);

        return store;
    }

    private async Task<ISyncStore> ConnectedStore(string kind)
    {
        var store = NewStore(kind);
        await store.ConnectAsync(CancellationToken.None);
        Assert.True(store.IsConnected);
        return store;
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task AppendAsync_TwoEntries_GivesIncreasingIds(string kind)
    {
        var store = await ConnectedStore(kind);

        var first = await store.AppendAsync(Payload("a"));
        var second = await store.AppendAsync(Payload("b"));

        Assert.True(first > StreamPosition.Zero);
        Assert.True(second > first);
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task ReadRangeAsync_AfterAnId_GivesOnlyTheLaterEntriesInOrder(string kind)
    {
        var store = await ConnectedStore(kind);
        var first = await store.AppendAsync(Payload("a"));
        var second = await store.AppendAsync(Payload("b"));
        var third = await store.AppendAsync(Payload("c"));

        var afterFirst = await store.ReadRangeAsync(first, 10);
        var afterThird = await store.ReadRangeAsync(third, 10);

        Assert.Equal(2, afterFirst.Count);
        Assert.Equal(second, afterFirst[0].Id);
        Assert.Equal(third, afterFirst[1].Id);
        Assert.Equal(Payload("b"), afterFirst[0].Envelope);
        Assert.Empty(afterThird);
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task ReadRangeAsync_WithACount_GivesNoMoreEntries(string kind)
    {
        var store = await ConnectedStore(kind);
        await store.AppendAsync(Payload("a"));
        await store.AppendAsync(Payload("b"));
        await store.AppendAsync(Payload("c"));

        var entries = await store.ReadRangeAsync(StreamPosition.Zero, 2);

        Assert.Equal(2, entries.Count);
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task ReadOldestAsync_OfAnEmptyStore_IsNull(string kind)
    {
        var store = await ConnectedStore(kind);

        Assert.Null(await store.ReadOldestAsync());
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task ReadOldestAsync_AfterATrim_GivesTheOldestKeptEntry(string kind)
    {
        var store = await ConnectedStore(kind);
        await store.AppendAsync(Payload("a"));
        var second = await store.AppendAsync(Payload("b"));
        await store.AppendAsync(Payload("c"));
        await store.TrimAsync(second, second);

        var oldest = await store.ReadOldestAsync();

        Assert.Equal(second, oldest.Id);
        Assert.Equal(Payload("b"), oldest.Envelope);
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task ReadTailAsync_OfAnEmptyStore_IsZero(string kind)
    {
        var store = await ConnectedStore(kind);

        Assert.Equal(StreamPosition.Zero, await store.ReadTailAsync());
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task ReadTailAsync_AfterTwoAppends_IsTheLastId(string kind)
    {
        var store = await ConnectedStore(kind);
        await store.AppendAsync(Payload("a"));
        var last = await store.AppendAsync(Payload("b"));

        Assert.Equal(last, await store.ReadTailAsync());
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task TrimAsync_ToAnId_KeepsThatEntryAndTheLaterOnes(string kind)
    {
        var store = await ConnectedStore(kind);
        await store.AppendAsync(Payload("a"));
        var second = await store.AppendAsync(Payload("b"));
        var third = await store.AppendAsync(Payload("c"));

        await store.TrimAsync(second, second);

        var entries = await store.ReadRangeAsync(StreamPosition.Zero, 10);
        Assert.Equal(2, entries.Count);
        Assert.Equal(second, entries[0].Id);
        Assert.Equal(third, entries[1].Id);
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task AppendAfterAsync_OnATailBelowThePosition_Throws(string kind)
    {
        var store = await ConnectedStore(kind);
        var tail = await store.AppendAsync(Payload("a"));

        foreach (var position in PositionsAbove(tail))
            await Assert.ThrowsAsync<StoreBehindException>(() => store.AppendAfterAsync(Payload("b"), position));

        Assert.Single(await store.ReadRangeAsync(StreamPosition.Zero, 10));
        Assert.Equal(tail, await store.ReadTailAsync());
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task AppendAfterAsync_OnAnEmptyStore_Appends(string kind)
    {
        var store = await ConnectedStore(kind);

        var id = await store.AppendAfterAsync(Payload("a"), new StreamPosition(42, 1));

        Assert.Equal(id, Assert.Single(await store.ReadRangeAsync(StreamPosition.Zero, 10)).Id);
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task AppendAfterAsync_OnTheSamePosition_Appends(string kind)
    {
        var store = await ConnectedStore(kind);
        var tail = await store.AppendAsync(Payload("a"));

        var id = await store.AppendAfterAsync(Payload("b"), tail);

        Assert.True(id > tail);
        Assert.Equal(id, await store.ReadTailAsync());
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task AppendAfterAsync_OnATailAboveThePosition_Appends(string kind)
    {
        var store = await ConnectedStore(kind);
        var tail = await store.AppendAsync(Payload("a"));

        // The sequence is above, but the time is below.
        var id = await store.AppendAfterAsync(Payload("b"), new StreamPosition(tail.Milliseconds - 1, tail.Sequence + 1));

        Assert.True(id > tail);
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task WriteSnapshotAsync_AboveTheTail_Throws(string kind)
    {
        var store = await ConnectedStore(kind);
        var tail = await store.AppendAsync(Payload("a"));
        var written = new Snapshot(Payload("old"), tail, "peer-1", DateTime.UtcNow, SyncProtocol.Version);
        await store.WriteSnapshotAsync(written);

        foreach (var position in PositionsAbove(tail))
            await Assert.ThrowsAsync<StoreBehindException>(() => store.WriteSnapshotAsync(written with { Model = Payload("new"), StreamId = position }));

        var read = await store.ReadSnapshotAsync();
        Assert.Equal(Payload("old"), read.Model);
        Assert.Equal(tail, read.StreamId);
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task TrimAsync_OnATailBelowThePosition_RemovesNothing(string kind)
    {
        var store = await ConnectedStore(kind);
        await store.AppendAsync(Payload("a"));
        var tail = await store.AppendAsync(Payload("b"));

        foreach (var position in PositionsAbove(tail))
            await Assert.ThrowsAsync<StoreBehindException>(() => store.TrimAsync(tail, position));

        Assert.Equal(2, (await store.ReadRangeAsync(StreamPosition.Zero, 10)).Count);
    }

    // One above in the sequence, and one above in the time with a lower sequence.
    private static StreamPosition[] PositionsAbove(StreamPosition id)
        => [new StreamPosition(id.Milliseconds, id.Sequence + 1), new StreamPosition(id.Milliseconds + 1, 0)];

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task ReadSnapshotAsync_OfAnEmptyStore_IsNull(string kind)
    {
        var store = await ConnectedStore(kind);

        Assert.Null(await store.ReadSnapshotAsync());
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task ReadSnapshotAsync_AfterAWrite_GivesTheWrittenSnapshot(string kind)
    {
        var store = await ConnectedStore(kind);
        var written = new Snapshot(Payload("model"), new StreamPosition(42, 1), "peer-1", new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc), SyncProtocol.Version);

        await store.WriteSnapshotAsync(written);
        var read = await store.ReadSnapshotAsync();

        Assert.Equal(written.Model, read.Model);
        Assert.Equal(written.StreamId, read.StreamId);
        Assert.Equal(written.WrittenBy, read.WrittenBy);
        Assert.Equal(written.WrittenAt, read.WrittenAt);
        Assert.Equal(DateTimeKind.Utc, read.WrittenAt.Kind);
        Assert.Equal(SyncProtocol.Version, read.Protocol);
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task ReadBlockingAsync_WithAnEntry_ReturnsAtOnce(string kind)
    {
        var store = await ConnectedStore(kind);
        await store.AppendAsync(Payload("a"));

        // The read must end with the entry before its own timeout ends.
        var timeout = Task.Delay(ReadTimeout);
        var entries = await store.ReadBlockingAsync(StreamPosition.Zero, 256, ReadTimeout, CancellationToken.None);

        Assert.Single(entries);
        Assert.False(timeout.IsCompleted);
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task ReadBlockingAsync_AnAppendFromASecondStore_WakesTheRead(string kind)
    {
        var reader = await ConnectedStore(kind);
        var writer = await ConnectedStore(kind);

        var timeout = Task.Delay(ReadTimeout);
        var reading = reader.ReadBlockingAsync(StreamPosition.Zero, 256, ReadTimeout, CancellationToken.None);
        await Task.Delay(200);
        Assert.False(reading.IsCompleted);

        var appended = await writer.AppendAsync(Payload("a"));
        var entries = await reading;

        // The append must wake the read before the read times out.
        Assert.Single(entries);
        Assert.Equal(appended, entries[0].Id);
        Assert.False(timeout.IsCompleted);
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task ReadBlockingAsync_WithNoEntry_GivesNothingAfterTheTimeout(string kind)
    {
        var store = await ConnectedStore(kind);

        var entries = await store.ReadBlockingAsync(StreamPosition.Zero, 256, TimeSpan.FromMilliseconds(100), CancellationToken.None);

        Assert.Empty(entries);
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task ReadBlockingAsync_WithACount_GivesNoMoreEntries(string kind)
    {
        var store = await ConnectedStore(kind);
        for (var i = 0; i < 5; i++)
            await store.AppendAsync(Payload("a"));

        var entries = await store.ReadBlockingAsync(StreamPosition.Zero, 2, TimeSpan.FromSeconds(5), CancellationToken.None);

        Assert.Equal(2, entries.Count);
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task ListPeersAsync_AfterAPeerWrite_GivesThePeer(string kind)
    {
        var store = await ConnectedStore(kind);
        var fields = new Dictionary<string, string>
        {
            ["name"] = "Studio",
            ["role"] = "studio",
            ["host"] = "desk",
            ["lastAppliedId"] = "7-0"
        };

        await store.WritePeerAsync("peer-1", fields, TimeSpan.FromSeconds(30));
        var peers = await store.ListPeersAsync();

        var peer = Assert.Single(peers);
        Assert.Equal("peer-1", peer.PeerID);
        Assert.Equal("Studio", peer.Name);
        Assert.Equal("studio", peer.Role);
        Assert.Equal("desk", peer.Host);
        Assert.Equal(new StreamPosition(7, 0), peer.LastAppliedId);
        Assert.Equal(1, peer.Protocol);
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task ListPeersAsync_AfterAPeerWriteWithAProtocol_GivesTheProtocol(string kind)
    {
        var store = await ConnectedStore(kind);
        var fields = new Dictionary<string, string> { ["name"] = "Studio", ["protocol"] = "2" };

        await store.WritePeerAsync("peer-1", fields, TimeSpan.FromSeconds(30));
        var peers = await store.ListPeersAsync();

        Assert.Equal(2, Assert.Single(peers).Protocol);
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task WritePeerAsync_WithoutAnEarlierField_RemovesThatField(string kind)
    {
        var store = await ConnectedStore(kind);
        var all = new Dictionary<string, string> { ["name"] = "Engine", ["host"] = "desk" };
        var fewer = new Dictionary<string, string> { ["name"] = "Engine" };

        for (var round = 1; round <= 2; round++)
        {
            await store.WritePeerAsync("peer-1", all, TimeSpan.FromSeconds(30));
            Assert.Equal("desk", Assert.Single(await store.ListPeersAsync()).Host);

            await store.WritePeerAsync("peer-1", fewer, TimeSpan.FromSeconds(30));
            var peer = Assert.Single(await store.ListPeersAsync());
            Assert.Equal("Engine", peer.Name);
            Assert.Equal(string.Empty, peer.Host);
        }
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task WritePeerAsync_WithNoFields_WritesNothing(string kind)
    {
        var store = await ConnectedStore(kind);
        var none = new Dictionary<string, string>();

        await store.WritePeerAsync("peer-1", none, TimeSpan.FromSeconds(30));
        Assert.Empty(await store.ListPeersAsync());

        await store.WritePeerAsync("peer-1", new Dictionary<string, string> { ["name"] = "Engine" }, TimeSpan.FromSeconds(30));
        await store.WritePeerAsync("peer-1", none, TimeSpan.FromSeconds(30));
        Assert.Equal("Engine", Assert.Single(await store.ListPeersAsync()).Name);
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task ListPeersAsync_AfterTheTimeToLive_GivesNoPeer(string kind)
    {
        var store = await ConnectedStore(kind);
        var fields = new Dictionary<string, string> { ["name"] = "Engine" };

        for (var round = 1; round <= 2; round++)
        {
            await store.WritePeerAsync("peer-1", fields, TimeSpan.FromSeconds(1));
            Assert.Single(await store.ListPeersAsync());

            var watch = Stopwatch.StartNew();
            while ((await store.ListPeersAsync()).Count > 0)
            {
                Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), "The peer did not end.");
                await Task.Delay(50);
            }
        }
    }

    [SkippableTheory]
    [MemberData(nameof(Stores))]
    public async Task AppendAsync_OnAStoreThatIsNotConnected_Throws(string kind)
    {
        var store = NewStore(kind);

        Assert.False(store.IsConnected);
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.AppendAsync(Payload("a")));
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.ReadSnapshotAsync());
    }
}
