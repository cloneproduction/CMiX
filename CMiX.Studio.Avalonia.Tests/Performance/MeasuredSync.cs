// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using System.Diagnostics;
using Avalonia.Threading;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.LiveValues;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// The peer of the Studio on a store in memory. It starts as in the application: it writes the messages and the snapshots.
internal sealed class MeasuredSync : IDisposable
{
    private const string Prefix = "cmix:test:measure";

    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    private readonly SyncPeer peer;

    private readonly ControlMessenger messenger;

    // The posts of the peer to the UI thread. Null when they go to the dispatcher of Avalonia at once.
    private readonly MainloopQueue? queue;

    private MeasuredSync(SyncPeer peer, ControlMessenger messenger, InMemorySyncStore store, MainloopQueue? queue)
    {
        this.peer = peer;
        this.messenger = messenger;
        this.queue = queue;
        Store = store;
    }

    public InMemorySyncStore Store { get; }

    public StreamPosition SnapshotId => Store.ReadSnapshotIdAsync().Result;

    public StreamPosition LastEntryId => Store.ReadTailAsync().Result;

    // Every message of the peer is in the store, and the peer applied each message of the store.
    public bool IsCaughtUp => peer.PendingMessages == 0 && peer.LastAppliedId == LastEntryId;

    public bool IsJoined => peer.IsJoined;

    // The error of the last message or of the store. Empty when there is none.
    public string Error => peer.ErrorMessage ?? string.Empty;

    // Two peers with the same store are two Studios.
    public static void UseStore(IServiceCollection services, InMemorySyncStore store) =>
        services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => _ => store);

    // On an empty store the peer pushes the project and joins. On a store with other data it waits for the push of the user.
    public static MeasuredSync Start(IServiceProvider provider, InMemorySyncStore store, TimeSpan compactionDelay)
    {
        var sync = StartPeer(provider, store, compactionDelay, null);
        sync.JoinWithPush();
        return sync;
    }

    // As Start, but the work of the peer for the UI thread waits for CatchUp. So a measure says when it runs.
    public static MeasuredSync StartOnQueue(IServiceProvider provider, InMemorySyncStore store, TimeSpan compactionDelay)
    {
        var sync = StartPeer(provider, store, compactionDelay, new MainloopQueue());
        sync.JoinWithPush();
        return sync;
    }

    // The peer of another Studio: it takes the project of the store. It makes no copy of the project, because that is work of another computer.
    public static MeasuredSync StartOnQueueAndPull(IServiceProvider provider, InMemorySyncStore store)
    {
        var sync = StartPeer(provider, store, SyncTimings.Default.CompactionDelay, new MainloopQueue());
        sync.peer.CompactionEnabled = false;
        sync.PumpUntil(() => sync.peer.Phase == SyncPhase.NotInSync);
        sync.Pull();
        return sync;
    }

    // On a store with another project. The peer waits for the push or the pull of the user.
    public static MeasuredSync StartNotInSync(IServiceProvider provider, InMemorySyncStore store)
    {
        var isChecking = false;
        void OnChanged(object? sender, PropertyChangedEventArgs e) => isChecking |= ((SyncPeer)sender!).Phase == SyncPhase.Checking;
        provider.GetRequiredService<SyncPeer>().PropertyChanged += OnChanged;
        var sync = StartPeer(provider, store, SyncTimings.Default.CompactionDelay, null);
        sync.PumpUntil(() => isChecking);
        sync.peer.PropertyChanged -= OnChanged;

        // It waits for the end of the start check, and it does nothing for a peer that is not joined.
        var checkEnds = sync.peer.PushWhenJoinedAsync();
        sync.PumpUntil(() => checkEnds.IsCompleted);
        Assert.Equal(SyncPhase.NotInSync, sync.peer.Phase);
        return sync;
    }

    private static MeasuredSync StartPeer(IServiceProvider provider, InMemorySyncStore store, TimeSpan compactionDelay, MainloopQueue? queue)
    {
        var peer = provider.GetRequiredService<SyncPeer>();
        var messenger = provider.GetRequiredService<ControlMessenger>();
        provider.GetRequiredService<EngineMessages>().Attach(peer);
        peer.CompactionDelay = compactionDelay;
        peer.StartAsStudio(messenger, queue is null ? action => Dispatcher.UIThread.Post(action) : queue.Post,
            SyncOptions.Defaults with { KeyPrefix = Prefix });
        return new MeasuredSync(peer, messenger, store, queue);
    }

    private void JoinWithPush()
    {
        PumpUntil(() => peer.IsJoined || peer.Phase == SyncPhase.NotInSync);
        if (!peer.IsJoined)
        {
            // The peer is also not in sync just before its start check. That check pushes too, so this push can be a second one.
            // It ends here, else it replaces the project of the store in the measure.
            var push = peer.PushAsync();
            PumpUntil(() => push.IsCompleted);
        }

        PumpUntil(() => peer.IsJoined && IsCaughtUp);
    }

    // The project of the store replaces the project of the peer.
    public void Pull()
    {
        var isPulled = false;
        void OnSnapshotApplied(object? sender, EventArgs e) => isPulled = true;
        peer.SnapshotApplied += OnSnapshotApplied;
        peer.PullCommand.Execute(null);
        PumpUntil(() => isPulled && peer.IsJoined && IsCaughtUp);
        peer.SnapshotApplied -= OnSnapshotApplied;
    }

    // Runs the command of Load from engine to its end. The click is one frame, and so is all the work that waits when the UI thread is free again.
    public void PullWith(IAsyncRelayCommand pull, FrameMeasure turns)
    {
        turns.Step("click Load from engine", () => pull.Execute(null));
        turns.EndFrame();
        while (pull.IsRunning)
        {
            WaitForJobs();
            turns.Step("do the work of the UI thread", TestServiceProviderFactory.Pump);
            turns.EndFrame();
        }
    }

    private void WaitForJobs()
    {
        var start = Stopwatch.GetTimestamp();
        while (!Dispatcher.UIThread.HasJobsWithPriority(DispatcherPriority.SystemIdle))
        {
            AssertInTime(start);
            Thread.Yield();
        }
    }

    // Runs the work of the peer on the UI thread, until the peer has every message of the store. The other threads work in the waits.
    public void CatchUp(Action<Action> wait)
    {
        queue!.Drain();
        while (!IsCaughtUp)
        {
            wait(WaitForWork);
            queue.Drain();
        }
    }

    private void WaitForWork()
    {
        var start = Stopwatch.GetTimestamp();
        while (queue!.Count == 0 && !IsCaughtUp)
        {
            AssertInTime(start);
            Thread.Yield();
        }
    }

    // Runs the work that the peer posts to the UI thread, until the condition is true.
    public void PumpUntil(Func<bool> condition)
    {
        var start = Stopwatch.GetTimestamp();
        while (!condition())
        {
            AssertInTime(start);
            queue?.Drain();
            Dispatcher.UIThread.RunJobs();
            Thread.Yield();
        }
    }

    private void AssertInTime(long start) =>
        Assert.True(Stopwatch.GetElapsedTime(start) < Limit, $"The sync did not get there: {peer.Status} {peer.ErrorMessage}");

    public void Dispose()
    {
        messenger.Unregister(peer);
        peer.Stop();
        PumpUntil(() => peer.Stopped.IsCompleted);
        TestServiceProviderFactory.Pump();
    }
}
