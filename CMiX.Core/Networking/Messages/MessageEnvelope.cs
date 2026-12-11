// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Store;

namespace CMiX.Core.Networking.Messages
{
    public class MessageEnvelope
    {
        public string SenderID { get; set; }
        public Guid MessageID { get; set; }
        // The version of the sender. The message of an older CMiX has 0.
        public int Protocol { get; set; }
        public IMessage Payload { get; set; }

        internal static MessageEnvelope Of(string senderId, IMessage payload) => new()
        {
            SenderID = senderId,
            MessageID = Guid.NewGuid(),
            Protocol = SyncProtocol.Version,
            Payload = payload
        };
    }
}
