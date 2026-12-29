// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using Avalonia.Threading;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Status;
using CMiX.Foundation.Networking.Store;
using CMiX.Studio.Avalonia.Tests.Support;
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

    private MeasuredSync(SyncPeer peer, ControlMessenger messenger, InMemorySyncStore store)
    {
        this.peer = peer;
        this.messenger = messenger;
        Store = store;
    }

    public InMemorySyncStore Store { get; }

    public StreamPosition SnapshotId => Store.ReadSnapshotIdAsync().Result;

    public StreamPosition LastEntryId => Store.Entries[^1].Id;

    // Every message of the peer is in the store and came back to it.
    public bool IsCaughtUp => peer.PendingMessages == 0 && peer.LastSentId == LastEntryId && peer.LastAppliedId == LastEntryId;

    // Two peers with the same store are two Studios.
    public static void UseStore(IServiceCollection services, InMemorySyncStore store) =>
        services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => _ => store);

    // On an empty store the peer pushes the project and joins. On a store with other data it waits for the push of the user.
    public static MeasuredSync Start(IServiceProvider provider, InMemorySyncStore store, TimeSpan compactionDelay)
    {
        var peer = provider.GetRequiredService<SyncPeer>();
        var messenger = provider.GetRequiredService<ControlMessenger>();
        provider.GetRequiredService<EngineMessages>().Attach(peer);
        peer.CompactionDelay = compactionDelay;
        peer.StartAsStudio(messenger, action => Dispatcher.UIThread.Post(action),
            SyncOptions.Defaults with { KeyPrefix = Prefix });

        var sync = new MeasuredSync(peer, messenger, store);
        sync.PumpUntil(() => peer.IsJoined || peer.Phase == SyncPhase.NotInSync);
        if (!peer.IsJoined)
            peer.PushCommand.Execute(null);
        sync.PumpUntil(() => peer.IsJoined && sync.IsCaughtUp);
        return sync;
    }

    // Runs the work that the peer posts to the UI thread, until the condition is true.
    public void PumpUntil(Func<bool> condition)
    {
        var start = Stopwatch.GetTimestamp();
        while (!condition())
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < Limit, $"The sync did not get there: {peer.Status} {peer.ErrorMessage}");
            Dispatcher.UIThread.RunJobs();
            Thread.Yield();
        }
    }

    public void Dispose()
    {
        messenger.Unregister(peer);
        peer.Stop();
        PumpUntil(() => peer.Stopped.IsCompleted);
        TestServiceProviderFactory.Pump();
    }
}
