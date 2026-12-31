// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Foundation.Networking.Store;

namespace CMiX.Foundation.Networking;

// The messages that the engine sends now. They follow the server and the prefix of the peer.
public sealed class EngineMessages
{
    // The channels of the messages by name. EngineMessageReader reads them.
    internal const string NamedPrefix = "engine:";

    private static readonly TimeSpan MaximumAge = TimeSpan.FromSeconds(0.5);

    private readonly ILatestMessages _messages;
    private readonly TimeProvider _time;
    private SyncPeer _peer;
    private volatile string _keyPrefix;

    public EngineMessages(ILatestMessages messages, TimeProvider time)
    {
        _messages = messages;
        _time = time;
    }

    // The count of all the messages that came from the engine.
    public long ReceivedMessages => _messages.ReceivedMessages;

    // The host calls it before the peer starts. A second call follows the new peer and leaves the old one.
    public void Attach(SyncPeer peer)
    {
        if (_peer is not null)
            _peer.PropertyChanged -= OnPeerPropertyChanged;

        _peer = peer;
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

    // The age of the newest message of a channel. Null when none came since the start.
    public TimeSpan? AgeOf(string name)
    {
        var keyPrefix = _keyPrefix;
        if (keyPrefix is null)
            return null;

        var message = _messages.Latest($"{keyPrefix}:{name}");
        if (message is null)
            return null;

        return _time.GetElapsedTime(message.ReceivedAt);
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
        _messages.Start(options, [$"{options.KeyPrefix}:modulators:ModulatorOutput:", $"{options.KeyPrefix}:{NamedPrefix}"]);
        _keyPrefix = options.KeyPrefix;
    }
}
