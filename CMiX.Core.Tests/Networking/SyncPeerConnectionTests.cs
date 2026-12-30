// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking;

// The first connect of a run, and a connection event at its end. The store is in memory.
public class SyncPeerConnectionTests
{
    [Fact]
    public async Task Connect_LateAndWithNoEvent_JoinsThroughThePoll()
    {
        var inner = new InMemorySyncStore();
        await WriteProjectSnapshotAsync(inner);
        var store = new SilentSyncStore(inner);
        var target = new RecordingSyncTarget();
        using var peer = CreatePeer(target, store, isWriter: false);

        peer.StartAndJoin(Options("Engine"));
        await WaitUntilAsync(() => store.ConnectCalls >= 2);
        Assert.False(peer.IsConnected);
        Assert.False(peer.IsJoined);

        store.SetConnected();

        await WaitUntilAsync(() => peer.IsJoined, detail: () => $"status={peer.Status} error={peer.ErrorMessage}");
        Assert.True(peer.IsConnected);
        Assert.Equal(1, target.SnapshotsApplied);
    }

    [Fact]
    public async Task Connect_ThatThrows_ShowsTheError()
    {
        var store = new SilentSyncStore(new InMemorySyncStore()) { ConnectError = new InvalidOperationException("The connect failed.") };
        var target = new RecordingSyncTarget();
        using var peer = CreatePeer(target, store, isWriter: false);

        peer.StartAndJoin(Options("Engine"));

        await WaitUntilAsync(() => peer.ErrorMessage == "The connect failed.", detail: () => $"error={peer.ErrorMessage}");
        Assert.False(peer.IsConnected);
        Assert.False(peer.IsJoined);
        Assert.Equal(0, target.SnapshotsApplied);

        peer.Stop();
        await peer.Stopped.WaitAsync(TimeSpan.FromSeconds(5));
    }

    // The error is of the connection that ended, as a wrong address that the user corrects.
    [Fact]
    public async Task Stop_AfterAConnectThatThrows_ClearsTheError()
    {
        var store = new SilentSyncStore(new InMemorySyncStore()) { ConnectError = new InvalidOperationException("The connect failed.") };
        using var peer = CreatePeer(new RecordingSyncTarget(), store, isWriter: false);

        for (var round = 0; round < 2; round++)
        {
            peer.StartAndJoin(Options("Engine"));
            await WaitUntilAsync(() => peer.ErrorMessage == "The connect failed.", detail: () => $"error={peer.ErrorMessage}");

            peer.Stop();
            await peer.Stopped.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.Equal(string.Empty, peer.ErrorMessage);
        }
    }

    // The test runs the posted actions, so the stop comes before the action of the event.
    [Fact]
    public async Task Stop_BeforeTheActionOfADisconnect_ShowsNoReason()
    {
        var store = new InMemorySyncStore();
        await WriteProjectSnapshotAsync(store);
        var queue = new MainloopQueue();
        using var peer = CreatePeer(new RecordingSyncTarget(), store, isWriter: false);
        peer.SetDispatcher(queue.Post);
        peer.StartAndJoin(Options("Engine"));
        await JoinAsync(peer, queue);

        store.SimulateDisconnect("The server is gone.");
        peer.Stop();
        Assert.True(peer.IsConnected);
        queue.Drain();

        Assert.Equal(string.Empty, peer.ErrorMessage);
        Assert.False(peer.IsConnected);

        await peer.Stopped.WaitAsync(TimeSpan.FromSeconds(5));
        queue.Drain();
        Assert.Equal(string.Empty, peer.ErrorMessage);
        Assert.False(peer.IsConnected);
    }
}
