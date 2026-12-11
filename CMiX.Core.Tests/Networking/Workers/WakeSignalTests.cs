// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Threading;
using System.Threading.Tasks;
using CMiX.Core.Networking.Workers;
using Xunit;

namespace CMiX.Core.Tests.Networking.Workers
{
    public class WakeSignalTests
    {
        private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(50);
        private static readonly TimeSpan Long = TimeSpan.FromSeconds(5);

        [Fact]
        public async Task WaitAsync_AfterSet_ReturnsTrue()
        {
            var signal = new WakeSignal();
            signal.Set();

            Assert.True(await signal.WaitAsync(Long, CancellationToken.None));
        }

        [Fact]
        public async Task WaitAsync_WithoutSet_ReturnsFalseAfterTheTimeout()
        {
            var signal = new WakeSignal();

            Assert.False(await signal.WaitAsync(Short, CancellationToken.None));
        }

        [Fact]
        public async Task WaitAsync_AfterManySets_ReturnsTrueOnceThenFalse()
        {
            var signal = new WakeSignal();
            signal.Set();
            signal.Set();
            signal.Set();

            Assert.True(await signal.WaitAsync(Long, CancellationToken.None));
            Assert.False(await signal.WaitAsync(Short, CancellationToken.None));
        }

        [Fact]
        public async Task WaitAsync_SetWhileWaiting_ReturnsTrue()
        {
            var signal = new WakeSignal();
            var wait = signal.WaitAsync(Long, CancellationToken.None);

            signal.Set();

            Assert.True(await wait);
        }

        [Fact]
        public async Task WaitAsync_CancelledToken_Throws()
        {
            var signal = new WakeSignal();
            using var source = new CancellationTokenSource();
            var wait = signal.WaitAsync(Long, source.Token);

            source.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => wait);
        }
    }
}
