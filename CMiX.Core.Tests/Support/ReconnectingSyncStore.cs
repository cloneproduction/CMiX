// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Store;

namespace CMiX.Core.Tests.Support
{
    // Raises ConnectionChanged(true) many times after the connect, like the ConnectionRestored
    // events of the Redis client.
    public sealed class ReconnectingSyncStore : ForwardingSyncStore
    {
        public ReconnectingSyncStore(ISyncStore inner) : base(inner)
        {
            inner.ConnectionChanged += (_, value) => ConnectionChanged?.Invoke(this, value);
        }

        public override event Action<ISyncStore, bool> ConnectionChanged;

        public override async Task ConnectAsync(CancellationToken ct)
        {
            await base.ConnectAsync(ct);
            _ = Task.Run(async () =>
            {
                for (var i = 0; i < 100; i++)
                {
                    ConnectionChanged?.Invoke(this, true);
                    await Task.Delay(1);
                }
            });
        }
    }
}
