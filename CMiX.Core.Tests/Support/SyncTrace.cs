// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;

namespace CMiX.Core.Tests.Support
{
    // The store calls, the target calls, the property changes and the events of one peer, in order.
    public sealed class SyncTrace
    {
        // These follow from the recorded ones.
        private static readonly HashSet<string> Derived = new() { "CanPull", "IsInSync", "Name", "Options", "Role", "Status" };

        private readonly object _gate = new();
        private readonly List<string> _lines = new();
        private string _lastPhase = string.Empty;

        public string[] Lines
        {
            get
            {
                lock (_gate)
                    return _lines.ToArray();
            }
        }

        public string[] LinesOf(params string[] starts)
            => Lines.Where(line => starts.Any(start => line.StartsWith(start, StringComparison.Ordinal))).ToArray();

        public string[] LinesWithout(params string[] starts)
            => Lines.Where(line => !starts.Any(start => line.StartsWith(start, StringComparison.Ordinal))).ToArray();

        public void Add(string line)
        {
            lock (_gate)
                _lines.Add(line);
        }

        public void Clear()
        {
            lock (_gate)
                _lines.Clear();
        }

        public void Follow(SyncPeer peer, ControlMessenger messenger)
        {
            peer.PropertyChanged += (_, e) => AddChange(peer, messenger, e.PropertyName);
            peer.SnapshotApplied += (_, _) => Add($"event SnapshotApplied at {peer.LastAppliedId}");
            peer.MessageApplied += (_, e) => Add($"event MessageApplied {e.Message.GetType().Name} at {peer.LastAppliedId}");
            peer.MessageSent += (_, e) => Add($"event MessageSent {e.Message.GetType().Name}");
        }

        private void AddChange(SyncPeer peer, ControlMessenger messenger, string property)
        {
            if (Derived.Contains(property))
                return;

            var value = typeof(SyncPeer).GetProperty(property)?.GetValue(peer);
            var line = $"{property}={value}";
            if (property == nameof(SyncPeer.IsJoined))
                line += messenger.IsPeerGateClosed ? ", gate closed" : ", gate open";

            if (property == nameof(SyncPeer.Phase))
                AddPhase(line);
            else
                Add(line);
        }

        // A notification of the same phase says nothing new.
        private void AddPhase(string line)
        {
            lock (_gate)
            {
                if (line == _lastPhase)
                    return;

                _lastPhase = line;
                _lines.Add(line);
            }
        }
    }
}
