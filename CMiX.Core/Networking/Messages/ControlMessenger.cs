// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Transactions;

namespace CMiX.Core.Networking.Messages
{
    public class ControlMessenger
    {
        private readonly List<IMessageSender> _senders = new();
        private readonly ChangeOrigins _origins;

        public ControlMessenger(ChangeOrigins origins) => _origins = origins;

        // True until the peer is joined. Only SyncPeer sets it.
        public bool IsPeerGateClosed { get; set; }

        // True while the peer gate is closed or the origin of the change sends no message. A blocked messenger drops every message.
        public bool IsSendingBlocked => IsPeerGateClosed || !_origins.SendsMessages;

        public void Register(IMessageSender sender) => _senders.Add(sender);
        public void Unregister(IMessageSender sender) => _senders.Remove(sender);

        public void SendMessage(IMessage message)
        {
            if (IsSendingBlocked) return;
            _senders.ForEach(s => s.SendMessage(message));
        }
    }
}
