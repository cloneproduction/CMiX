// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Store;
using VL.Serialization.MessagePack;

namespace CMiX.Core.Modulation;

// Reads the number that the engine plays now for an output of a modulator.
public sealed class ModulatorOutputReader
{
    private static readonly TimeSpan MaximumAge = TimeSpan.FromSeconds(0.5);

    private readonly SyncPeer _peer;
    private readonly ILatestMessages _messages;
    private readonly TimeProvider _time;
    private volatile Session _session;

    public ModulatorOutputReader(SyncPeer peer, ILatestMessages messages, TimeProvider time)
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

    // The first number of a float output. Null when the newest message is older than 0.5 s or holds no number.
    // Only the UI thread calls it.
    public float? FloatOf(Guid modulatorID, string outputName)
    {
        var session = _session;
        if (session is null || string.IsNullOrEmpty(outputName))
            return null;

        var channel = $"{session.ChannelPrefix}{modulatorID}:{outputName}";
        var message = _messages.Latest(channel);
        if (message is null || _time.GetElapsedTime(message.ReceivedAt) > MaximumAge)
            return null;

        return session.NumberOf(channel, message);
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
        var session = new Session($"{options.KeyPrefix}:modulators:ModulatorOutput:");
        _messages.Start(options, session.ChannelPrefix);
        _session = session;
    }

    // One start of the messages: its prefix, and the last decoded message of each channel.
    private sealed class Session
    {
        private readonly Dictionary<string, DecodedMessage> _decoded = [];

        public Session(string channelPrefix)
        {
            ChannelPrefix = channelPrefix;
        }

        public string ChannelPrefix { get; }

        // Decodes a message only once, also a bad one.
        public float? NumberOf(string channel, LatestMessage message)
        {
            if (_decoded.TryGetValue(channel, out var decoded) && ReferenceEquals(decoded.Message, message))
                return decoded.Number;

            var number = FirstNumberOf(message.Payload);
            _decoded[channel] = new DecodedMessage(message, number);
            return number;
        }

        // The payload is the time of the engine and the list of numbers. Null for another format.
        private static float? FirstNumberOf(byte[] payload)
        {
            try
            {
                var (_, numbers) = MessagePackSerialization.Deserialize<(double, float[])>(new ReadOnlyMemory<byte>(payload));
                if (numbers is null || numbers.Length == 0)
                    return null;

                return numbers[0];
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    private sealed record DecodedMessage(LatestMessage Message, float? Number);
}
