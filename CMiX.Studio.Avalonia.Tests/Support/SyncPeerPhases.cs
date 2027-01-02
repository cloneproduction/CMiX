// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using Avalonia.Threading;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Shell.Networking;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Studio.Avalonia.Tests.Support;

// Puts the peer of a provider, which never starts, in a phase and gives it readings of the peers.
internal sealed class SyncPeerPhases : IDisposable
{
    private readonly SyncPeer peer;
    private readonly NetworkStatus status;
    private readonly SyncState state;

    public SyncPeerPhases(IServiceProvider provider)
    {
        peer = provider.GetRequiredService<SyncPeer>();
        status = provider.GetRequiredService<NetworkStatus>();
        state = (SyncState)typeof(SyncPeer).GetField("_state", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(peer)!;
        status.Attach();
    }

    public static StreamPosition Tail { get; } = new(5, 0);

    public static PeerInfo Engine(string host = "DL-WALL-01", bool isPrimary = true, StreamPosition? position = null) =>
        new(host, host, "engine", host, position ?? Tail, SyncProtocol.Version) { Report = EngineRows.Report with { IsPrimary = isPrimary } };

    // As the peer: the start check comes before the phase NotInSync.
    public void Show(SyncPhase phase)
    {
        if (phase == SyncPhase.NotInSync)
            Show(SyncPhase.Checking);
        ShowAtOnce(phase);
    }

    public void ShowAtOnce(SyncPhase phase)
    {
        state.IsStarted = phase != SyncPhase.NotStarted;
        state.ClearUpdateNeeded();
        state.ClearStoreOlder();
        state.WasConnected = phase != SyncPhase.Connecting;
        state.IsConnected = phase is not (SyncPhase.NotStarted or SyncPhase.Connecting or SyncPhase.Reconnecting);
        state.IsJoined = phase == SyncPhase.Connected;
        if (phase == SyncPhase.UpdateNeeded)
            state.MarkUpdateNeeded();
        if (phase == SyncPhase.OlderStore)
            state.MarkStoreOlder();
        state.SetActivity(phase is SyncPhase.Checking or SyncPhase.Joining or SyncPhase.Pushing ? phase : null);
        Dispatcher.UIThread.RunJobs();
    }

    public void LoseConnectionWhileJoined() => state.IsConnected = false;

    public void Read(params PeerInfo[] peers) => ReadAt(Tail, peers);

    public void ReadAt(StreamPosition tail, params PeerInfo[] peers)
    {
        typeof(SyncPeer).GetMethod("OnPeersListed", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(peer, [new PeersListedEventArgs(peers, tail)]);
        Dispatcher.UIThread.RunJobs();
    }

    public void Dispose() => status.Detach();
}
