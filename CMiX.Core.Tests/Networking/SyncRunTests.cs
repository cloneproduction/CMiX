// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Threading;
using System.Threading.Tasks;
using CMiX.Core.Networking;
using Xunit;

namespace CMiX.Core.Tests.Networking
{
    public class SyncRunTests
    {
        private static SyncRun NewRun() => SyncRun.AsWriter(null, SyncTimings.Default, new CancellationTokenSource());

        [Fact]
        public async Task Step_RunNotEnded_ReturnsTheResult()
        {
            var run = NewRun();

            var result = await run.Step(Task.FromResult(42));
            await run.Step(Task.CompletedTask);

            Assert.Equal(42, result);
        }

        [Fact]
        public async Task Step_RunEnded_ThrowsOperationCanceledException()
        {
            var run = NewRun();
            run.End();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.Step(Task.FromResult(42)));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.Step(Task.CompletedTask));
        }

        [Fact]
        public async Task Step_RunEndsWhileTheTaskRuns_ThrowsOperationCanceledException()
        {
            var run = NewRun();
            var store = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

            var step = run.Step(store.Task);
            run.End();
            store.SetResult(42);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => step);
        }

        [Fact]
        public async Task Step_TaskFails_ThrowsTheErrorOfTheTask()
        {
            var run = NewRun();
            run.End();

            await Assert.ThrowsAsync<InvalidOperationException>(() => run.Step(Task.FromException(new InvalidOperationException())));
        }

        [Fact]
        public void ThrowIfEnded_RunNotEnded_DoesNotThrow()
        {
            var run = NewRun();

            run.ThrowIfEnded();
        }

        [Fact]
        public void ThrowIfEnded_RunEnded_ThrowsOperationCanceledException()
        {
            var run = NewRun();
            run.End();

            Assert.ThrowsAny<OperationCanceledException>(() => run.ThrowIfEnded());
        }
    }
}
