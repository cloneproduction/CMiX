// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Undo;

namespace CMiX.Core.Networking.Messages
{
    public class ControlMessenger
    {
        private readonly List<IMessageSender> _senders = new();
        private readonly ChangeOrigins _origins;
        private readonly List<IMessage> _held = new();
        private int _holds;

        public ControlMessenger(ChangeOrigins origins) => _origins = origins;

        // True while the peer is not joined and no push runs. Only SyncState sets it.
        public bool IsPeerGateClosed { get; set; }

        // True while the peer gate is closed or the origin of the change sends no message. A blocked messenger drops every message.
        public bool IsSendingBlocked => IsPeerGateClosed || !_origins.SendsMessages;

        public void Register(IMessageSender sender) => _senders.Add(sender);
        public void Unregister(IMessageSender sender) => _senders.Remove(sender);

        public void SendMessage(IMessage message)
        {
            if (IsSendingBlocked)
                return;

            if (_holds > 0)
            {
                _held.Add(message);
                return;
            }

            SendNow(message);
        }

        // Holds the messages until the last hold ends, then sends them as one.
        public IDisposable Hold()
        {
            _holds++;
            return new HoldScope(this);
        }

        private void Release()
        {
            _holds--;
            if (_holds == 0)
                SendHeld();
        }

        private void SendHeld()
        {
            var messages = _held.ToArray();
            _held.Clear();

            if (IsPeerGateClosed || messages.Length == 0)
                return;

            if (messages.Length == 1)
                SendNow(messages[0]);
            else
                SendNow(new MessageTransaction(ManagerIDs.Project, messages));
        }

        private void SendNow(IMessage message) => _senders.ForEach(s => s.SendMessage(message));

        private sealed class HoldScope : IDisposable
        {
            private readonly ControlMessenger _messenger;
            private bool _isDisposed;

            public HoldScope(ControlMessenger messenger) => _messenger = messenger;

            public void Dispose()
            {
                if (_isDisposed)
                    return;
                _isDisposed = true;
                _messenger.Release();
            }
        }
    }
}
