// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Messages;

namespace CMiX.Core.Networking
{
    public class ControlMessenger
    {
        private readonly List<IMessageSender> _senders = new();
        private int _blockCount;

        // True until the peer is joined. Only SyncPeer sets it.
        public bool IsPeerGateClosed { get; set; }

        // True while the peer gate is closed or a Block scope is open. A blocked messenger drops every message.
        public bool IsSendingBlocked => IsPeerGateClosed || Volatile.Read(ref _blockCount) > 0;

        public BlockScope Block()
        {
            Interlocked.Increment(ref _blockCount);
            return new BlockScope(this);
        }

        public void Register(IMessageSender sender) => _senders.Add(sender);
        public void Unregister(IMessageSender sender) => _senders.Remove(sender);

        public void SendMessage(IMessage message)
        {
            if (IsSendingBlocked) return;
            _senders.ForEach(s => s.SendMessage(message));
        }

        public readonly struct BlockScope : IDisposable
        {
            private readonly ControlMessenger _owner;

            internal BlockScope(ControlMessenger owner) => _owner = owner;

            public void Dispose() => Interlocked.Decrement(ref _owner._blockCount);
        }
    }
}
