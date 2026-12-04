// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Messages;

namespace CMiX.Core.Tests.Support
{
    // Records the applied messages and snapshots instead of a Project, so a test needs no full graph.
    public class RecordingSyncTarget : ISyncTarget
    {
        private readonly object _gate = new();
        private readonly List<IMessage> _applied = new();

        public ProjectModel Model { get; set; } = new();
        public int SnapshotsApplied { get; private set; }

        public IReadOnlyList<IMessage> Applied
        {
            get
            {
                lock (_gate)
                    return _applied.ToArray();
            }
        }

        public ProjectModel Capture() => Model;

        public void ApplySnapshot(ProjectModel model)
        {
            lock (_gate)
            {
                Model = model;
                SnapshotsApplied++;
            }
        }

        public void Apply(IMessage message)
        {
            lock (_gate)
            {
                if (message is MessageProjectSnapshot snapshot)
                {
                    Model = snapshot.Model;
                    SnapshotsApplied++;
                }
                _applied.Add(message);
            }
        }
    }
}
