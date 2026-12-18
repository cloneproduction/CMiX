// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Store;

namespace CMiX.Core.Tests.Support
{
    // A store that raises no connection event. The test sets the connection, or an error of the connect.
    public sealed class SilentSyncStore : ForwardingSyncStore
    {
        private int _connectCalls;
        private volatile bool _connected;

        public SilentSyncStore(ISyncStore inner) : base(inner)
        {
        }

        public int ConnectCalls => Volatile.Read(ref _connectCalls);

        public Exception ConnectError { get; set; }

        public override bool IsConnected => _connected;
        public override string LastError => string.Empty;
        public override event Action<ISyncStore, bool> ConnectionChanged { add { } remove { } }

        public void SetConnected() => _connected = true;

        public override Task ConnectAsync(CancellationToken ct)
        {
            Interlocked.Increment(ref _connectCalls);
            if (ConnectError is not null)
                throw ConnectError;

            return Task.CompletedTask;
        }
    }
}
