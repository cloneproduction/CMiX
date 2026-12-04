using CMiX.Core.Compositing;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Core.Tests.Sync
{
    public class ControlMessengerTests
    {
        [Fact]
        public void SendMessage_WhileSendingIsBlocked_DropsEverything()
        {
            var messenger = new ControlMessenger();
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
            var messenger = new ControlMessenger();
            var sender = new RecordingMessageSender();
            messenger.Register(sender);

            messenger.SendMessage(new MessageValueChanged());
            messenger.SendMessage(new MessageProjectSnapshot(Guid.NewGuid(), new ProjectModel()));

            Assert.Equal(2, sender.Sent.Count);
        }

        [Fact]
        public void Block_Nested_SendsOnlyAfterTheLastScopeEnds()
        {
            var messenger = new ControlMessenger();
            var sender = new RecordingMessageSender();
            messenger.Register(sender);

            using (messenger.Block())
            {
                using (messenger.Block())
                    messenger.SendMessage(new MessageValueChanged());

                Assert.True(messenger.IsSendingBlocked);
                messenger.SendMessage(new MessageValueChanged());
            }

            Assert.False(messenger.IsSendingBlocked);
            messenger.SendMessage(new MessageValueChanged());
            Assert.Single(sender.Sent);
        }

        [Fact]
        public void Block_WhileThePeerGateIsClosed_KeepsTheGateClosedAfterTheScope()
        {
            var messenger = new ControlMessenger();
            messenger.IsPeerGateClosed = true;

            using (messenger.Block())
                Assert.True(messenger.IsSendingBlocked);

            Assert.True(messenger.IsSendingBlocked);
        }

        [Fact]
        public void Block_WhenThePeerGateOpensInsideTheScope_StaysBlockedUntilTheScopeEnds()
        {
            var messenger = new ControlMessenger();
            messenger.IsPeerGateClosed = true;

            using (messenger.Block())
            {
                messenger.IsPeerGateClosed = false;
                Assert.True(messenger.IsSendingBlocked);
            }

            Assert.False(messenger.IsSendingBlocked);
        }
    }
}
