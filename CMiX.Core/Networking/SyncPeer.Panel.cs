// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Windows.Input;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Status;
using CMiX.Core.Networking.Store;

namespace CMiX.Core.Networking
{
    public partial class SyncPeer
    {
        public Guid PeerID { get; } = Guid.NewGuid();

        public ICommand PushCommand { get; }
        public ICommand PullCommand { get; }
        public ObservableCollection<PeerInfo> Peers => _state.Peers;

        public int PendingMessages => _state.PendingMessages;

        // Completes when the loops have returned and the store is disposed. Completed before the first Start.
        public Task Stopped => _stopped?.Task ?? Task.CompletedTask;

        public event EventHandler<MessageAppliedEventArgs> MessageApplied;
        public event EventHandler<MessageSentEventArgs> MessageSent;

        // Raised on the dispatcher thread after the target applied a snapshot.
        public event EventHandler SnapshotApplied;

        public bool IsConnected => _state.IsConnected;

        public bool IsJoined
        {
            get => _state.IsJoined;
            set => _state.IsJoined = value;
        }

        public StreamPosition LastAppliedId => _state.LastAppliedId;
        public StreamPosition TailId => _state.TailId;
        public StreamPosition LastSentId => _state.LastSentId;

        public string ErrorMessage
        {
            get => _state.ErrorMessage;
            set => _state.ErrorMessage = value;
        }

        public long SentMessages => _state.SentMessages;
        public long AppliedMessages => _state.AppliedMessages;

        public bool IsInSync => _state.IsInSync;
        public bool CanPull => _state.CanPull;
        public SyncPhase Phase => _state.Phase;
        public string Status => _state.Status;
    }
}
