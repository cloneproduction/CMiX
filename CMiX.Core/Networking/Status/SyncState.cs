// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Networking.Store;
using CMiX.Core.Networking.Workers;

namespace CMiX.Core.Networking.Status
{
    // The status, the positions, the counters and the error text of a peer. It lives as long as the peer.
    internal sealed partial class SyncState : ObservableObject
    {
        private const string OlderStoreTextOfWriter = "The data in Redis comes from an older CMiX. Push replaces it with the open project.";
        private const string OlderStoreTextOfReader = "The data in Redis comes from an older CMiX. The engine waits until the Studio pushes.";

        private readonly ControlMessenger _messenger;
        private readonly OutgoingQueue _outgoing;

        private volatile bool _isStarted;
        private SyncPhase? _activity;
        // True while the store holds a newer protocol. The dispatcher writes it.
        private volatile bool _isUpdateNeeded;
        // True while the store holds an older protocol. The dispatcher writes it.
        private volatile bool _isStoreOlder;
        // The last store reason the peer showed. A clear must not wipe another message.
        private string _storeError = string.Empty;

        public SyncState(ControlMessenger messenger, OutgoingQueue outgoing)
        {
            _messenger = messenger;
            _outgoing = outgoing;
            _messenger.IsPeerGateClosed = true;
        }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsInSync), nameof(Phase), nameof(Status))]
        private bool _isConnected;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsInSync), nameof(Phase), nameof(Status), nameof(CanPull))]
        private bool _isJoined;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsInSync))]
        private StreamPosition _lastAppliedId;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsInSync))]
        private StreamPosition _tailId;

        [ObservableProperty]
        private StreamPosition _lastSentId;

        [ObservableProperty]
        private string _errorMessage = string.Empty;

        [ObservableProperty]
        private long _sentMessages;

        [ObservableProperty]
        private long _appliedMessages;

        public ObservableCollection<PeerInfo> Peers { get; } = new();

        public bool ListPeersEnabled { get; set; }

        // Only a writer appends entries and pushes. Engines read and apply.
        public bool IsWriter { get; set; }

        // True between a Start and a Stop.
        public bool IsStarted
        {
            get => _isStarted;
            set => _isStarted = value;
        }

        // True when the run had a connection.
        public bool WasConnected { get; set; }

        public bool IsUpdateNeeded => _isUpdateNeeded;

        public bool IsStoreOlder => _isStoreOlder;

        public int PendingMessages => _outgoing.PendingCount;

        public bool IsInSync => IsConnected && IsJoined && LastAppliedId == TailId;

        public bool CanPull => !IsJoined && !IsStoreOlder;

        // Another thread writes _activity, so the getter reads it once.
        public SyncPhase Phase
        {
            get
            {
                var activity = _activity;
                if (!_isStarted)
                    return SyncPhase.NotStarted;
                if (IsUpdateNeeded)
                    return SyncPhase.UpdateNeeded;
                if (!IsConnected && WasConnected)
                    return SyncPhase.Reconnecting;
                if (!IsConnected)
                    return SyncPhase.Connecting;
                if (IsStoreOlder && activity != SyncPhase.Pushing)
                    return SyncPhase.OlderStore;
                if (activity.HasValue)
                    return activity.Value;
                if (!IsJoined)
                    return SyncPhase.NotInSync;
                return SyncPhase.Connected;
            }
        }

        public string Status => SyncPhaseText.Of(Phase);

        private string OlderStoreText
        {
            get
            {
                if (IsWriter) return OlderStoreTextOfWriter;

                return OlderStoreTextOfReader;
            }
        }

        // The flags change at once. They raise no notification.
        public void ClearFlags()
        {
            _activity = null;
            _isUpdateNeeded = false;
            ClearConnectionFlags();
        }

        public void ClearConnectionFlags()
        {
            WasConnected = false;
            _storeError = string.Empty;
        }

        // A new store can restart its IDs, so the positions go back to zero. Runs on the dispatcher thread.
        public void Reset()
        {
            LastSentId = StreamPosition.Zero;
            LastAppliedId = StreamPosition.Zero;
            TailId = StreamPosition.Zero;
            IsConnected = false;
            IsJoined = false;
            UpdateSending();
            ClearStoreOlder();
            Peers.Clear();
            NotifyPhase();
        }

        public void SetActivity(SyncPhase? activity)
        {
            _activity = activity;
            UpdateSending();
            NotifyPhase();
        }

        // The tail only moves up.
        public void AdvanceTo(StreamPosition position)
        {
            LastAppliedId = position;
            if (position > TailId) TailId = position;
        }

        public void ReplacePeers(IReadOnlyList<PeerInfo> peers)
        {
            Peers.Clear();
            foreach (var peer in peers)
                Peers.Add(peer);
        }

        // The peer leaves the joined state, so it appends nothing to the newer data.
        public void MarkUpdateNeeded()
        {
            IsJoined = false;
            ClearStoreOlder();
            _isUpdateNeeded = true;
            NotifyPhase();
        }

        // The peer leaves the joined state, so the user pushes or pulls. Runs on the dispatcher thread.
        public void MarkNotInSync()
        {
            IsJoined = false;
            ClearStoreOlder();
            NotifyPhase();
        }

        // Runs on the dispatcher thread.
        public void ClearUpdateNeeded()
        {
            if (!IsUpdateNeeded) return;

            _isUpdateNeeded = false;
            NotifyPhase();
        }

        // The peer leaves the joined state and shows why.
        public void MarkStoreOlder()
        {
            ClearUpdateNeeded();
            _isStoreOlder = true;
            IsJoined = false;
            ErrorMessage = OlderStoreText;
            NotifyStoreOlder();
        }

        // Runs on the dispatcher thread. It clears ErrorMessage only when it still shows the older store.
        public void ClearStoreOlder()
        {
            if (!IsStoreOlder) return;

            _isStoreOlder = false;
            if (ErrorMessage == OlderStoreText)
                ErrorMessage = string.Empty;

            NotifyStoreOlder();
        }

        // Clears ErrorMessage only when it still shows the store error. Runs on the dispatcher thread.
        // Runs on the dispatcher thread.
        public void ShowConnected()
        {
            WasConnected = true;
            IsConnected = true;
            ClearStoreError();
            NotifyPhase();
        }

        private void ClearStoreError()
        {
            if (ErrorMessage == _storeError)
                ErrorMessage = string.Empty;

            _storeError = string.Empty;
        }

        // Shows a reason only when it is not empty.
        public void ShowStoreError(string reason)
        {
            if (reason.Length == 0)
                return;

            ErrorMessage = reason;
            _storeError = reason;
        }

        public void NotifyPendingMessages() => OnPropertyChanged(nameof(PendingMessages));

        public void NotifyPhase()
        {
            OnPropertyChanged(nameof(Phase));
            OnPropertyChanged(nameof(Status));
        }

        private void NotifyStoreOlder()
        {
            OnPropertyChanged(nameof(CanPull));
            NotifyPhase();
        }

        // The queue appends only while joined, so old edits never land on a store the user has not chosen.
        partial void OnIsJoinedChanged(bool value) => UpdateSending();

        partial void OnIsConnectedChanged(bool value) => UpdateSending();

        private void UpdateSending()
        {
            var isPushing = _activity == SyncPhase.Pushing;
            // The messages of a push wait in the queue.
            _messenger.IsPeerGateClosed = !IsJoined && !isPushing;

            if (IsJoined && IsConnected && !isPushing)
                _outgoing.Open();
            else
                _outgoing.Close();
        }
    }
}
