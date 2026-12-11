using CMiX.Core.Compositing;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Transactions;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Networking.Messages
{
    public class ControlMessengerTests
    {
        [Fact]
        public void SendMessage_WhileSendingIsBlocked_DropsEverything()
        {
            var messenger = SyncWaits.CreateMessenger();
            var sender = new RecordingMessageSender();
            messenger.Register(sender);
            messenger.IsPeerGateClosed = true;

            messenger.SendMessage(new MessageValueChanged());
            messenger.SendMessage(new MessageProjectSnapshot(Guid.NewGuid(), new ProjectModel()));

            Assert.Empty(sender.Sent);
        }

        [Fact]
        public void SendMessage_WhileSendingIsNotBlocked_SendsEverything()
        {
            var messenger = SyncWaits.CreateMessenger();
            var sender = new RecordingMessageSender();
            messenger.Register(sender);

            messenger.SendMessage(new MessageValueChanged());
            messenger.SendMessage(new MessageProjectSnapshot(Guid.NewGuid(), new ProjectModel()));

            Assert.Equal(2, sender.Sent.Count);
        }

        [Fact]
        public void SendMessage_InNestedOriginsThatSendNothing_SendsOnlyAfterTheLastScopeEnds()
        {
            var origins = new ChangeOrigins();
            var messenger = new ControlMessenger(origins);
            var sender = new RecordingMessageSender();
            messenger.Register(sender);

            using (origins.Enter(ChangeOrigin.Load))
            {
                using (origins.Enter(ChangeOrigin.Peer))
                    messenger.SendMessage(new MessageValueChanged());

                Assert.True(messenger.IsSendingBlocked);
                messenger.SendMessage(new MessageValueChanged());
            }

            Assert.False(messenger.IsSendingBlocked);
            messenger.SendMessage(new MessageValueChanged());
            Assert.Single(sender.Sent);
        }

        [Fact]
        public void IsSendingBlocked_WhileThePeerGateIsClosed_StaysTrueAfterTheOriginEnds()
        {
            var origins = new ChangeOrigins();
            var messenger = new ControlMessenger(origins);
            messenger.IsPeerGateClosed = true;

            using (origins.Enter(ChangeOrigin.Load))
                Assert.True(messenger.IsSendingBlocked);

            Assert.True(messenger.IsSendingBlocked);
        }

        [Fact]
        public void IsSendingBlocked_WhenThePeerGateOpensInALoad_StaysTrueUntilTheOriginEnds()
        {
            var origins = new ChangeOrigins();
            var messenger = new ControlMessenger(origins);
            messenger.IsPeerGateClosed = true;

            using (origins.Enter(ChangeOrigin.Load))
            {
                messenger.IsPeerGateClosed = false;
                Assert.True(messenger.IsSendingBlocked);
            }

            Assert.False(messenger.IsSendingBlocked);
        }

        [Fact]
        public void Hold_OneMessage_SendsItAsItIs()
        {
            var messenger = SyncWaits.CreateMessenger();
            var sender = new RecordingMessageSender();
            messenger.Register(sender);
            var message = new MessageValueChanged();

            using (messenger.Hold())
            {
                messenger.SendMessage(message);
                Assert.Empty(sender.Sent);
            }

            Assert.Same(message, Assert.Single(sender.Sent));
        }

        [Fact]
        public void Hold_TwoMessages_SendsOneTransactionInOrder()
        {
            var messenger = SyncWaits.CreateMessenger();
            var sender = new RecordingMessageSender();
            messenger.Register(sender);
            var first = new MessageValueChanged();
            var second = new MessageProjectSnapshot(Guid.NewGuid(), new ProjectModel());

            using (messenger.Hold())
            {
                messenger.SendMessage(first);
                messenger.SendMessage(second);
            }

            var transaction = Assert.IsType<MessageTransaction>(Assert.Single(sender.Outgoing));
            Assert.Equal(ManagerIDs.Project, transaction.ID);
            Assert.Equal(new IMessage[] { first, second }, transaction.Messages);
        }

        [Fact]
        public void Hold_Nested_SendsAtTheEndOfTheOuterOne()
        {
            var messenger = SyncWaits.CreateMessenger();
            var sender = new RecordingMessageSender();
            messenger.Register(sender);

            using (messenger.Hold())
            {
                using (messenger.Hold())
                    messenger.SendMessage(new MessageValueChanged());

                Assert.Empty(sender.Sent);
                messenger.SendMessage(new MessageValueChanged());
            }

            var transaction = Assert.IsType<MessageTransaction>(Assert.Single(sender.Outgoing));
            Assert.Equal(2, transaction.Messages.Count);
        }

        [Fact]
        public void Hold_NoMessage_SendsNothing()
        {
            var messenger = SyncWaits.CreateMessenger();
            var sender = new RecordingMessageSender();
            messenger.Register(sender);

            messenger.Hold().Dispose();

            Assert.Empty(sender.Sent);
        }

        [Fact]
        public void Hold_GateThatCloses_SendsNothing()
        {
            var messenger = SyncWaits.CreateMessenger();
            var sender = new RecordingMessageSender();
            messenger.Register(sender);

            using (messenger.Hold())
            {
                messenger.SendMessage(new MessageValueChanged());
                messenger.IsPeerGateClosed = true;
            }

            messenger.IsPeerGateClosed = false;
            messenger.Hold().Dispose();

            Assert.Empty(sender.Sent);
        }

        [Fact]
        public void Dispose_Twice_SendsOnce()
        {
            var messenger = SyncWaits.CreateMessenger();
            var sender = new RecordingMessageSender();
            messenger.Register(sender);

            var outer = messenger.Hold();
            var inner = messenger.Hold();
            messenger.SendMessage(new MessageValueChanged());

            inner.Dispose();
            inner.Dispose();
            Assert.Empty(sender.Sent);

            outer.Dispose();
            outer.Dispose();
            Assert.Single(sender.Sent);
        }

        [Fact]
        public void Dispose_ThatThrowsInASender_DoesNotSendTheMessagesAgain()
        {
            var messenger = SyncWaits.CreateMessenger();
            var sender = new RecordingMessageSender();
            var throwing = new ThrowingMessageSender();
            messenger.Register(sender);
            messenger.Register(throwing);

            var hold = messenger.Hold();
            messenger.SendMessage(new MessageValueChanged());
            Assert.Throws<InvalidOperationException>(hold.Dispose);

            messenger.Unregister(throwing);
            hold.Dispose();
            messenger.Hold().Dispose();

            Assert.Single(sender.Sent);
        }

        private sealed class ThrowingMessageSender : IMessageSender
        {
            public void SendMessage(IMessage message) => throw new InvalidOperationException();
        }
    }
}
