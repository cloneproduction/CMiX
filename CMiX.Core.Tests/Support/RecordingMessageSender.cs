using CMiX.Core.Networking.Messages;

namespace CMiX.Core.Tests.Support
{
    // A message sender that just records what it was sent, for tests that assert on which
    // messages went out rather than on any real network effect.
    public class RecordingMessageSender : IMessageSender
    {
        // Every message, with the parts of a transaction one by one.
        public List<IMessage> Sent { get; } = new();

        // The messages as they went out: a transaction is one message.
        public List<IMessage> Outgoing { get; } = new();

        public void SendMessage(IMessage message)
        {
            Outgoing.Add(message);

            if (message is MessageTransaction transaction)
                Sent.AddRange(transaction.Messages);
            else
                Sent.Add(message);
        }
    }
}
