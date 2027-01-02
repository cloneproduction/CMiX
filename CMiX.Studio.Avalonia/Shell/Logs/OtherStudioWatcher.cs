// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Shell.Logs;

// Sends one warning to the footer for each other Studio that is on the show.
public sealed class OtherStudioWatcher
{
    private const string StudioRole = "studio";

    private readonly SyncPeer peer;
    private readonly Log log;
    private readonly HashSet<string> warned = [];

    public OtherStudioWatcher(SyncPeer peer, Log log)
    {
        this.peer = peer;
        this.log = log;
    }

    // The host calls this once.
    public void Attach()
    {
        peer.Peers.CollectionChanged += OnPeersChanged;
        WarnOf(peer.Peers);
    }

    private void OnPeersChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null)
            WarnOf(e.NewItems);
    }

    // The store check writes the list again at each check, so a peer id gets its warning only one time.
    private void WarnOf(IEnumerable peers)
    {
        foreach (var item in peers)
        {
            if (item is not PeerInfo info || info.Role != StudioRole || info.PeerID == peer.PeerID.ToString())
                continue;
            if (!warned.Add(info.PeerID))
                continue;

            log.Warning(UiText.Format("Another Studio is on this show: {0} on {1}.", info.Name, info.Host));
        }
    }
}
