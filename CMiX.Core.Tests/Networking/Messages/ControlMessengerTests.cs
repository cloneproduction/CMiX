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
    }
}
