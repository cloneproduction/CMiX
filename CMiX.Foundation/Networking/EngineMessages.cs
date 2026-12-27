// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Foundation.Networking.Store;

namespace CMiX.Foundation.Networking;

// The messages that the engine sends now. They follow the server and the prefix of the peer.
public sealed class EngineMessages
{
    private static readonly TimeSpan MaximumAge = TimeSpan.FromSeconds(0.5);

    private readonly SyncPeer _peer;
    private readonly ILatestMessages _messages;
    private readonly TimeProvider _time;
    private volatile string _keyPrefix;

    public EngineMessages(SyncPeer peer, ILatestMessages messages, TimeProvider time)
    {
        _peer = peer;
        _messages = messages;
        _time = time;
    }

    // The host calls it once, before the peer starts.
    public void Attach()
    {
        _peer.PropertyChanged += OnPeerPropertyChanged;
        if (_peer.Options is not null)
            StartMessages();
    }

    // The newest message of a channel, by its name after the prefix. Null when it is older than 0.5 s.
    public LatestMessage Fresh(string name)
    {
        var keyPrefix = _keyPrefix;
        if (keyPrefix is null)
            return null;

        var message = _messages.Latest($"{keyPrefix}:{name}");
        if (message is null || _time.GetElapsedTime(message.ReceivedAt) > MaximumAge)
            return null;

        return message;
    }

    // The peer raises the change inside its Start, under its lock.
    private void OnPeerPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SyncPeer.Options))
            StartMessages();
    }

    private void StartMessages()
    {
        var options = _peer.Options;
        _messages.Start(options, [$"{options.KeyPrefix}:modulators:ModulatorOutput:", $"{options.KeyPrefix}:beat"]);
        _keyPrefix = options.KeyPrefix;
    }
}
