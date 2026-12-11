// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Workers;
using CMiX.Core.Tests.Support;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Networking.Workers
{
    public class StreamFollowerTests
    {
        // The test runs the posted actions, so the stop comes between the post and the run of the apply.
        [Fact]
        public async Task Start_StoppedAfterTheRepairPostedItsSnapshot_AppliesNothing()
        {
            var store = new InMemorySyncStore();
            await store.ConnectAsync(default);
            var id = await store.AppendAsync(Envelope("other", new MessageOnClick(Guid.NewGuid())));
            await store.WriteSnapshotAsync(SnapshotOf(ModelWithOneComposition(), id));
            var queue = new MainloopQueue();
            var dispatcher = new SyncDispatcher();
            dispatcher.Set(queue.Post);
            // Every read begins with a check of the gap.
            var timings = Fast with { StalePause = TimeSpan.FromMilliseconds(-1) };
            using var cts = new CancellationTokenSource();
            var run = SyncRun.AsReader(store, timings, cts, dispatcher);
            var target = new RecordingSyncTarget();
            var state = new SyncState(new ControlMessenger(), new OutgoingQueue());
            var follower = new StreamFollower(run, new MessageApplier(target, "own", state), state);

            follower.Start();
            await WaitUntilAsync(() => queue.Count == 1);
            queue.Drain();
            await WaitUntilAsync(() => queue.Count == 1);

            run.End();
            cts.Cancel();
            queue.Drain();
            await follower.Running.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.Equal(0, target.SnapshotsApplied);
            Assert.Equal(0, state.AppliedMessages);
        }
    }
}
