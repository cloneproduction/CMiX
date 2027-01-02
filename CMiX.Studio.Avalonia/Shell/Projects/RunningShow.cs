// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using Avalonia.Threading;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Studio.Avalonia.Shell.Networking;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// Says that an engine runs a project that is not the one of the Studio, and that Redis still holds it.
public sealed partial class RunningShow : ObservableObject
{
    private readonly SyncPeer peer;
    private readonly EngineList engines;

    // True after a reading of this connection with no peer above the tail. With one above it, Redis holds an older project.
    private bool isShowInStore;

    // True until the start check, which follows each connection of a peer that is not joined.
    private bool isCheckDue = true;

    [ObservableProperty]
    private bool isShown;

    public RunningShow(SyncPeer peer, NetworkStatus networkStatus)
    {
        this.peer = peer;
        engines = networkStatus.Engines;
        PullCommand = networkStatus.Setup.PullCommand;
        peer.PropertyChanged += OnPeerChanged;
        peer.PeersListed += OnPeersListed;
        engines.PropertyChanged += OnEnginesChanged;
    }

    public ICommand PullCommand { get; }

    // The PC of the primary engine. Null without a primary.
    public string? HostName => engines.Primary?.Host;

    private void OnPeerChanged(object? sender, PropertyChangedEventArgs e)
    {
        isShowInStore &= peer.IsConnected;
        if (!peer.IsConnected)
            isCheckDue = !peer.IsJoined;
        else if (peer.Phase == SyncPhase.Checking)
            isCheckDue = false;
        if (e.PropertyName == nameof(SyncPeer.Phase))
            Dispatcher.UIThread.Post(Update);
    }

    private void OnPeersListed(object? sender, PeersListedEventArgs e)
    {
        isShowInStore = !e.Peers.Any(other => other.PeerID != peer.PeerID.ToString() && other.LastAppliedId > e.Tail);
        Dispatcher.UIThread.Post(Update);
    }

    private void OnEnginesChanged(object? sender, PropertyChangedEventArgs e) => Dispatcher.UIThread.Post(Update);

    // Each change posts it: the list of the engines can get a reading later than this class.
    private void Update()
    {
        IsShown = isShowInStore && !isCheckDue && peer.Phase == SyncPhase.NotInSync && engines.RunningCount > 0;
        OnPropertyChanged(nameof(HostName));
    }
}
