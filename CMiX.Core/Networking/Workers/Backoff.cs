// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking.Workers
{
    // The wait between two tries. It starts at MinBackoff and doubles after each wait, up to MaxBackoff.
    // It always waits, so a call that fails at once does not make a tight loop.
    public sealed class Backoff
    {
        private readonly SyncTimings _timings;
        private TimeSpan _delay;

        public Backoff(SyncTimings timings)
        {
            _timings = timings;
            _delay = timings.MinBackoff;
        }

        // The length of the next wait.
        public TimeSpan Delay => _delay;

        public async Task WaitAsync(CancellationToken ct)
        {
            await Task.Delay(_delay, ct).ConfigureAwait(false);
            Grow();
        }

        // The wake ends the wait early.
        public async Task WaitAsync(WakeSignal wake, CancellationToken ct)
        {
            await wake.WaitAsync(_delay, ct).ConfigureAwait(false);
            Grow();
        }

        private void Grow()
        {
            _delay = TimeSpan.FromTicks(Math.Min(_delay.Ticks * 2, _timings.MaxBackoff.Ticks));
        }
    }
}
