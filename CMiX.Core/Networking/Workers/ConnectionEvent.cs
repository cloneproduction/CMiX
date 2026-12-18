// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Store;

namespace CMiX.Core.Networking.Workers
{
    internal static class ConnectionEvent
    {
        // A connection event of the store during the wait sets the wake.
        public static async Task WaitAsync(ISyncStore store, Func<WakeSignal, Task> wait)
        {
            var wake = new WakeSignal();
            void OnChanged(ISyncStore sender, bool value)
            {
                if (value && ReferenceEquals(sender, store))
                    wake.Set();
            }

            store.ConnectionChanged += OnChanged;
            try
            {
                await wait(wake).ConfigureAwait(false);
            }
            finally
            {
                store.ConnectionChanged -= OnChanged;
            }
        }
    }
}
