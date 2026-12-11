// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking
{
    public partial class SyncPeer
    {
        public SyncOptions Options { get; private set; }
        public string Name => Options?.PeerName ?? string.Empty;
        public string Role => Options?.Role ?? string.Empty;

        public bool ListPeersEnabled
        {
            get => _state.ListPeersEnabled;
            set => _state.ListPeersEnabled = value;
        }

        // Only a writer appends entries and pushes. Engines read and apply.
        public bool IsWriter
        {
            get => _state.IsWriter;
            set => _state.IsWriter = value;
        }

        // The time values of the sync. Start takes the set that its run uses.
        public SyncTimings Timings { get; set; } = SyncTimings.Default;

        // How long a value change waits before the compactor writes a new snapshot. Tests shorten it.
        public TimeSpan CompactionDelay
        {
            get => Timings.CompactionDelay;
            set => Timings = Timings with { CompactionDelay = value };
        }

        // How many entries one read returns, and one dispatched action applies. Set before Start.
        public int ReadBatch
        {
            get => Timings.ReadBatch;
            set => Timings = Timings with { ReadBatch = value };
        }

        // A follower that made no read for this long checks the gap first. Tests shorten it.
        public TimeSpan FollowerStalePause
        {
            get => Timings.StalePause;
            set => Timings = Timings with { StalePause = value };
        }
    }
}
