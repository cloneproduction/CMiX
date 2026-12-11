// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Workers;
using Xunit;

namespace CMiX.Core.Tests.Networking.Workers
{
    public class BackoffTests
    {
        private static readonly SyncTimings Short = SyncTimings.Default with
        {
            MinBackoff = TimeSpan.FromMilliseconds(10),
            MaxBackoff = TimeSpan.FromMilliseconds(40)
        };

        private static readonly SyncTimings Long = SyncTimings.Default with
        {
            MinBackoff = TimeSpan.FromSeconds(5),
            MaxBackoff = TimeSpan.FromSeconds(10)
        };

        [Fact]
        public void Delay_New_IsMinBackoff()
        {
            var backoff = new Backoff(Short);

            Assert.Equal(Short.MinBackoff, backoff.Delay);
        }

        [Fact]
        public async Task WaitAsync_Repeated_DoublesTheDelayUpToMaxBackoff()
        {
            var backoff = new Backoff(Short);

            await backoff.WaitAsync(CancellationToken.None);
            Assert.Equal(TimeSpan.FromMilliseconds(20), backoff.Delay);

            await backoff.WaitAsync(CancellationToken.None);
            Assert.Equal(TimeSpan.FromMilliseconds(40), backoff.Delay);

            await backoff.WaitAsync(CancellationToken.None);
            Assert.Equal(TimeSpan.FromMilliseconds(40), backoff.Delay);
        }

        [Fact]
        public async Task WaitAsync_WithoutAWake_WaitsTheDelay()
        {
            var backoff = new Backoff(Short);
            var watch = Stopwatch.StartNew();

            await backoff.WaitAsync(new WakeSignal(), CancellationToken.None);

            Assert.True(watch.Elapsed >= TimeSpan.FromMilliseconds(5), $"The wait took {watch.Elapsed}.");
            Assert.Equal(TimeSpan.FromMilliseconds(20), backoff.Delay);
        }

        [Fact]
        public async Task WaitAsync_AWakeBeforeTheWait_ReturnsAtOnceAndDoublesTheDelay()
        {
            var backoff = new Backoff(Long);
            var wake = new WakeSignal();
            wake.Set();
            var watch = Stopwatch.StartNew();

            await backoff.WaitAsync(wake, CancellationToken.None);

            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2), $"The wait took {watch.Elapsed}.");
            Assert.Equal(Long.MaxBackoff, backoff.Delay);
        }

        [Fact]
        public async Task WaitAsync_AWakeDuringTheWait_ReturnsAtOnce()
        {
            var backoff = new Backoff(Long);
            var wake = new WakeSignal();
            var watch = Stopwatch.StartNew();
            var wait = backoff.WaitAsync(wake, CancellationToken.None);

            wake.Set();
            await wait;

            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2), $"The wait took {watch.Elapsed}.");
        }

        [Fact]
        public async Task WaitAsync_CancelledToken_ThrowsAndKeepsTheDelay()
        {
            var backoff = new Backoff(Long);
            using var source = new CancellationTokenSource();
            var wait = backoff.WaitAsync(source.Token);

            source.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => wait);
            Assert.Equal(Long.MinBackoff, backoff.Delay);
        }
    }
}
