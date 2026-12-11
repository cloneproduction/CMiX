// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Transactions;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Networking.Messages
{
    public class ValueSyncTests
    {
        private sealed class Scene
        {
            public ValueSync Sync { get; init; }
            public FakeTimeProvider Time { get; init; }
            public ControlMessenger Messenger { get; init; }
            public RecordingMessageSender Sender { get; init; }
            public UndoManager UndoManager { get; init; }
            public GenericValue<float> Value { get; init; }
            public ChangeOrigins Origins { get; init; }

            public void Change()
            {
                Sync.Changing(Value);
                Sync.Changed(Value);
            }

            public void AssertOneValueChanged()
            {
                var message = Assert.IsType<MessageValueChanged>(Assert.Single(Sender.Sent));
                Assert.Equal(Value.ID, message.ID);
            }
        }

        private sealed class ActionUndoCommand : IUndoCommand
        {
            private readonly Action _undo;
            public ActionUndoCommand(Action undo) => _undo = undo;
            public void Execute() { }
            public void Undo() => _undo();
        }

        private static Scene Create() => Create(TestServiceProviderFactory.Create());

        private static Scene Create(IServiceProvider provider)
        {
            var undoManager = provider.GetRequiredService<UndoManager>();
            var messenger = provider.GetRequiredService<ControlMessenger>();
            var sender = new RecordingMessageSender();
            messenger.Register(sender);
            var time = new FakeTimeProvider { Now = 1000 };
            var origins = provider.GetRequiredService<ChangeOrigins>();
            var sync = new ValueSync(undoManager, messenger, time, origins);
            var value = new GenericValue<float>(sync, provider.GetRequiredService<ControlRegistry>());
            value.Activate();
            return new Scene
            {
                Sync = sync,
                Time = time,
                Messenger = messenger,
                Sender = sender,
                UndoManager = undoManager,
                Value = value,
                Origins = origins,
            };
        }

        [Fact]
        public void Changing_ThenChanged_PushesOneValueChangedUndoCommandAndSendsOneMessage()
        {
            var fixture = Create();

            fixture.Change();

            Assert.True(fixture.UndoManager.CanUndo);
            fixture.AssertOneValueChanged();
        }

        [Fact]
        public void Changing_ThenChangedWhileTheUndoManagerApplies_SendsButPushesNothing()
        {
            var fixture = Create();
            fixture.UndoManager.Push(new ActionUndoCommand(fixture.Change));

            fixture.UndoManager.Undo();

            Assert.False(fixture.UndoManager.CanUndo);
            Assert.True(fixture.UndoManager.CanRedo);
            fixture.AssertOneValueChanged();
        }

        [Theory]
        [InlineData(ChangeOrigin.Load)]
        [InlineData(ChangeOrigin.Peer)]
        public void Value_SetUnderLoadOrPeer_SendsNothingAndRecordsNoStepUntilTheScopeEnds(ChangeOrigin origin)
        {
            var fixture = Create();

            using (fixture.Origins.Enter(origin))
                fixture.Value.Value = 5f;

            Assert.Equal(5f, fixture.Value.Value);
            Assert.Empty(fixture.Sender.Sent);
            Assert.False(fixture.UndoManager.CanUndo);

            fixture.Value.Value = 6f;

            fixture.AssertOneValueChanged();
            Assert.Equal(1, fixture.UndoManager.StepCount);
        }

        [Theory]
        [InlineData(ChangeOrigin.Load)]
        [InlineData(ChangeOrigin.Peer)]
        public void Value_SetWhenMomentaryUnderLoadOrPeer_SendsNothing(ChangeOrigin origin)
        {
            var fixture = Create();
            fixture.Value.IsMomentary = true;

            using (fixture.Origins.Enter(origin))
                fixture.Value.Value = 5f;

            Assert.Equal(5f, fixture.Value.Value);
            Assert.Empty(fixture.Sender.Sent);
        }

        [Fact]
        public void Send_OutsideADrag_SendsOneMessageAndPushesNothing()
        {
            var fixture = Create();

            fixture.Sync.Send(fixture.Value);

            Assert.False(fixture.UndoManager.CanUndo);
            fixture.AssertOneValueChanged();
        }

        [Fact]
        public void Send_WhenTheMessengerIsBlocked_SendsNothing()
        {
            var fixture = Create();
            fixture.Messenger.IsPeerGateClosed = true;

            fixture.Sync.Send(fixture.Value);

            Assert.Empty(fixture.Sender.Sent);
        }

        [Fact]
        public void Changed_OutsideADrag_SendsEveryWrite()
        {
            var fixture = Create();

            for (int i = 1; i <= 20; i++)
                fixture.Value.Value = i;

            Assert.Equal(20, fixture.Sender.Sent.Count);
        }

        [Fact]
        public void Send_DuringADrag_IsThrottledAndRecordsNothing()
        {
            var fixture = Create();

            using (fixture.Sync.BeginDrag())
            {
                for (int i = 0; i < 50; i++)
                    fixture.Sync.Send(fixture.Value);

                Assert.Single(fixture.Sender.Sent);

                fixture.Time.Now += 1000;
                fixture.Sync.Send(fixture.Value);

                Assert.Equal(2, fixture.Sender.Sent.Count);
            }

            Assert.False(fixture.UndoManager.CanUndo);
        }

        [Fact]
        public void BeginDrag_Then100Writes_SendsOnceAndRecordsNothingUntilTheEnd()
        {
            var fixture = Create();

            using (fixture.Sync.BeginDrag())
            {
                for (int i = 0; i < 100; i++)
                    fixture.Change();

                Assert.Single(fixture.Sender.Sent);
                Assert.False(fixture.UndoManager.CanUndo);

                fixture.Time.Now += 1000;
                fixture.Change();

                Assert.Equal(2, fixture.Sender.Sent.Count);
                Assert.False(fixture.UndoManager.CanUndo);
            }

            Assert.True(fixture.UndoManager.CanUndo);
        }

        [Fact]
        public void BeginDrag_ThenDispose_SendsThePendingValueOnceAndRecordsOneStep()
        {
            var fixture = Create();
            fixture.Value.Value = 1f;
            fixture.Sender.Sent.Clear();
            fixture.UndoManager.Clear();

            using (fixture.Sync.BeginDrag())
            {
                fixture.Value.Value = 2f;
                fixture.Value.Value = 3f;
            }

            Assert.Equal(2, fixture.Sender.Sent.Count);
            Assert.Equal(3f, ((GenericValueModel<float>)((MessageValueChanged)fixture.Sender.Sent[^1]).Value).Value);
            fixture.UndoManager.Undo();
            Assert.Equal(1f, fixture.Value.Value);
            Assert.False(fixture.UndoManager.CanUndo);
        }

        [Fact]
        public void Cancel_AfterWrites_PutsBackTheStartValueSendsItOnceAndRecordsNothing()
        {
            var fixture = Create();
            fixture.Value.Value = 1f;
            fixture.Sender.Sent.Clear();
            fixture.UndoManager.Clear();

            var drag = fixture.Sync.BeginDrag();
            fixture.Value.Value = 2f;
            fixture.Value.Value = 3f;
            fixture.Sender.Sent.Clear();

            drag.Cancel();

            Assert.Equal(1f, fixture.Value.Value);
            fixture.AssertOneValueChanged();
            Assert.Equal(1f, ((GenericValueModel<float>)((MessageValueChanged)fixture.Sender.Sent[0]).Value).Value);
            Assert.False(fixture.UndoManager.CanUndo);
        }

        [Fact]
        public void Dispose_AfterCancel_DoesNothing()
        {
            var fixture = Create();
            var drag = fixture.Sync.BeginDrag();
            fixture.Value.Value = 2f;
            drag.Cancel();
            fixture.Sender.Sent.Clear();

            drag.Dispose();

            Assert.Empty(fixture.Sender.Sent);
            Assert.False(fixture.UndoManager.CanUndo);
            Assert.Equal(0f, fixture.Value.Value);
        }

        [Fact]
        public void Cancel_AfterCancel_DoesNothing()
        {
            var fixture = Create();
            var drag = fixture.Sync.BeginDrag();
            fixture.Value.Value = 2f;
            drag.Cancel();
            fixture.Sender.Sent.Clear();

            drag.Cancel();

            Assert.Empty(fixture.Sender.Sent);
            Assert.False(fixture.UndoManager.CanUndo);
        }

        [Fact]
        public void Changed_AfterCancel_RecordsAtOnce()
        {
            var fixture = Create();
            var drag = fixture.Sync.BeginDrag();
            fixture.Value.Value = 2f;
            drag.Cancel();

            fixture.Value.Value = 5f;

            Assert.True(fixture.UndoManager.CanUndo);
            fixture.UndoManager.Undo();
            Assert.Equal(0f, fixture.Value.Value);
        }

        [Fact]
        public void BeginDrag_WithNothingPending_RecordsAndSendsNothingMore()
        {
            var fixture = Create();

            using (fixture.Sync.BeginDrag())
                fixture.Change();

            fixture.AssertOneValueChanged();
            Assert.True(fixture.UndoManager.CanUndo);
        }

        [Fact]
        public void BeginDrag_OfAMomentaryValue_SendsThePendingValueAndRecordsNothing()
        {
            var fixture = Create();

            using (fixture.Sync.BeginDrag())
            {
                fixture.Sync.Send(fixture.Value);
                fixture.Sync.Send(fixture.Value);
            }

            Assert.Equal(2, fixture.Sender.Sent.Count);
            Assert.False(fixture.UndoManager.CanUndo);
        }

        [Fact]
        public void Dispose_OfAStaleHandle_EndsNothing()
        {
            var fixture = Create();
            var first = fixture.Sync.BeginDrag();
            first.Dispose();
            var second = fixture.Sync.BeginDrag();
            fixture.Change();

            first.Dispose();
            fixture.Change();

            Assert.Single(fixture.Sender.Sent);
            Assert.False(fixture.UndoManager.CanUndo);

            second.Dispose();

            Assert.Equal(2, fixture.Sender.Sent.Count);
            Assert.True(fixture.UndoManager.CanUndo);
        }

        [Fact]
        public void BeginDrag_WhileADragIsOpen_EndsTheFirstDrag()
        {
            var fixture = Create();
            fixture.Sync.BeginDrag();
            fixture.Change();
            fixture.Change();

            using (fixture.Sync.BeginDrag())
            {
                Assert.Equal(2, fixture.Sender.Sent.Count);
                Assert.True(fixture.UndoManager.CanUndo);
            }
        }

        [Fact]
        public void Changed_OfAnotherValueDuringADrag_RecordsAtOnce()
        {
            var provider = TestServiceProviderFactory.Create();
            var fixture = Create(provider);
            var other = Create(provider);

            using (fixture.Sync.BeginDrag())
            {
                fixture.Change();
                Assert.False(fixture.UndoManager.CanUndo);
                other.Change();

                Assert.True(fixture.UndoManager.CanUndo);
                var message = Assert.IsType<MessageValueChanged>(fixture.Sender.Sent.Last());
                Assert.Equal(other.Value.ID, message.ID);
            }
        }

        // Opens a drag with one value sent and one value that waits.
        private static IValueDrag BeginThrottledDrag(Scene fixture, SynchronizationContext context, float sent, float waiting)
        {
            var before = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(context);
            try
            {
                var drag = fixture.Sync.BeginDrag();
                fixture.Value.Value = sent;
                fixture.Value.Value = waiting;
                return drag;
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(before);
            }
        }

        private static float[] SentValues(Scene fixture) =>
            fixture.Sender.Sent.Select(m => ((GenericValueModel<float>)((MessageValueChanged)m).Value).Value).ToArray();

        [Fact]
        public void WriteInDrag_ThenNoMove_SendsTheLastValue()
        {
            var fixture = Create();
            var context = new QueuedSynchronizationContext();

            using (BeginThrottledDrag(fixture, context, 1f, 2f))
            {
                fixture.Value.Value = 3f;
                fixture.Time.Now += 2000;
                fixture.Time.FireDueTimers();

                Assert.Equal(new[] { 1f }, SentValues(fixture));

                context.RunPosts();

                Assert.Equal(new[] { 1f, 3f }, SentValues(fixture));

                fixture.Value.Value = 4f;

                Assert.Equal(new[] { 1f, 3f }, SentValues(fixture));

                fixture.Time.Now += 2000;
                fixture.Time.FireDueTimers();
                context.RunPosts();

                Assert.Equal(new[] { 1f, 3f, 4f }, SentValues(fixture));
                Assert.Equal(1, fixture.Time.TimerCount);
            }
        }

        [Fact]
        public void WriteInDrag_BeforeTheIntervalEnds_PostsNothing()
        {
            var fixture = Create();
            var context = new QueuedSynchronizationContext();

            using (BeginThrottledDrag(fixture, context, 1f, 2f))
            {
                fixture.Time.Now += 999;
                fixture.Time.FireDueTimers();

                Assert.Equal(0, context.PostCount);
            }
        }

        [Fact]
        public void WriteInDrag_WithNoThrottledWrite_MakesNoTimer()
        {
            var fixture = Create();
            var context = new QueuedSynchronizationContext();

            using (BeginThrottledDrag(fixture, context, 1f, 1f))
                Assert.Equal(0, fixture.Time.TimerCount);
        }

        [Fact]
        public void WriteInDrag_WithNoContext_MakesNoTimerAndSendsTheLastValueAtTheEnd()
        {
            var fixture = Create();

            using (BeginThrottledDrag(fixture, null, 1f, 2f))
                Assert.Equal(0, fixture.Time.TimerCount);

            Assert.Equal(new[] { 1f, 2f }, SentValues(fixture));
        }

        [Fact]
        public void EndDrag_AfterTheTail_SendsNothingMore()
        {
            var fixture = Create();
            var context = new QueuedSynchronizationContext();

            using (BeginThrottledDrag(fixture, context, 1f, 2f))
            {
                fixture.Time.Now += 2000;
                fixture.Time.FireDueTimers();
                context.RunPosts();
            }

            Assert.Equal(new[] { 1f, 2f }, SentValues(fixture));
            Assert.Equal(0, fixture.Time.TimerCount);
            Assert.Equal(1, fixture.UndoManager.StepCount);
            fixture.UndoManager.Undo();
            Assert.Equal(0f, fixture.Value.Value);
        }

        [Fact]
        public void Tail_AfterTheEnd_SendsNothing()
        {
            var fixture = Create();
            var context = new QueuedSynchronizationContext();
            var drag = BeginThrottledDrag(fixture, context, 1f, 2f);
            fixture.Time.Now += 2000;
            fixture.Time.FireDueTimers();

            drag.Dispose();
            context.RunPosts();

            Assert.Equal(new[] { 1f, 2f }, SentValues(fixture));
        }

        [Fact]
        public void Tail_AfterACancel_SendsNothing()
        {
            var fixture = Create();
            var context = new QueuedSynchronizationContext();
            var drag = BeginThrottledDrag(fixture, context, 1f, 2f);
            fixture.Time.Now += 2000;
            fixture.Time.FireDueTimers();

            drag.Cancel();
            context.RunPosts();

            Assert.Equal(new[] { 1f, 0f }, SentValues(fixture));
            Assert.Equal(0, fixture.Time.TimerCount);
            Assert.False(fixture.UndoManager.CanUndo);
        }

        [Fact]
        public void Tail_OfAnOlderDrag_SendsNothing()
        {
            var fixture = Create();
            var context = new QueuedSynchronizationContext();
            BeginThrottledDrag(fixture, context, 1f, 2f);
            fixture.Time.Now += 2000;
            fixture.Time.FireDueTimers();

            using (BeginThrottledDrag(fixture, context, 3f, 4f))
            {
                fixture.Time.Now += 2000;
                context.RunPosts();

                Assert.Equal(new[] { 1f, 2f, 3f }, SentValues(fixture));
                Assert.Equal(1, fixture.Time.TimerCount);
            }
        }

        [Fact]
        public void Tail_ThatRunsInTheNextInterval_WaitsForItsEnd()
        {
            var fixture = Create();
            var context = new QueuedSynchronizationContext();

            using (BeginThrottledDrag(fixture, context, 1f, 2f))
            {
                fixture.Time.Now += 2000;
                fixture.Time.FireDueTimers();
                fixture.Value.Value = 3f;
                fixture.Value.Value = 4f;
                context.RunPosts();

                Assert.Equal(new[] { 1f, 3f }, SentValues(fixture));

                fixture.Time.Now += 2000;
                fixture.Time.FireDueTimers();
                context.RunPosts();

                Assert.Equal(new[] { 1f, 3f, 4f }, SentValues(fixture));
            }
        }

        [Fact]
        public void ValueSyncFactory_Called_GivesANewSyncEachTime()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ValueSyncFactory>();

            var first = factory();
            var second = factory();

            Assert.NotSame(first, second);
        }
    }
}
