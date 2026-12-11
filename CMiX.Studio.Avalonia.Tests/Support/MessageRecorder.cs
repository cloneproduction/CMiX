// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Messages;

namespace CMiX.Studio.Avalonia.Tests.Support
{
    // A message sender that keeps every message it gets, in order, with the parts of a transaction one by one.
    internal sealed class MessageRecorder : IMessageSender
    {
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
