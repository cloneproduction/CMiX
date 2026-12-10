// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking.Workers
{
    // One latched wake. A wake before the wait is not lost. Many wakes before one wait count as one.
    public sealed class WakeSignal
    {
        private readonly SemaphoreSlim _latch = new(0, 1);

        public void Set()
        {
            if (_latch.CurrentCount > 0)
                return;

            try
            {
                _latch.Release();
            }
            catch (SemaphoreFullException)
            {
            }
        }

        public Task<bool> WaitAsync(TimeSpan timeout, CancellationToken ct)
        {
            return _latch.WaitAsync(timeout, ct);
        }
    }
}
