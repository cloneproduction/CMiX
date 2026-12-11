// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Store;

namespace CMiX.Core.Tests.Support
{
    // A store that keeps its handlers after a remove, like the store of a run that subscribed
    // after its own Stop. Only the sender tells such a store from the current one.
    public sealed class LingeringSyncStore : ForwardingSyncStore
    {
        private Action<ISyncStore, bool> _handlers;
        private string _lastError = string.Empty;

        public LingeringSyncStore(InMemorySyncStore inner) : base(inner)
        {
        }

        public override string LastError => _lastError;

        public override event Action<ISyncStore, bool> ConnectionChanged
        {
            add => _handlers += value;
            remove { }
        }

        public void SimulateDisconnect(string reason)
        {
            _lastError = reason;
            _handlers?.Invoke(this, false);
        }
    }
}
