// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Foundation;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;

namespace CMiX.Core.Tests.Support;

// Records the applied messages and snapshots instead of a Project, so a test needs no full graph.
public class RecordingSyncTarget : ISyncTarget
{
    private readonly object _gate = new();
    private readonly List<IMessage> _applied = [];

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

    public IControlModel Capture() => Model;

    public void ApplySnapshot(IControlModel model)
    {
        lock (_gate)
        {
            Model = (ProjectModel)model;
            SnapshotsApplied++;
        }
    }

    public void Apply(IMessage message)
    {
        lock (_gate)
        {
            if (message is MessageProjectSnapshot snapshot)
            {
                Model = (ProjectModel)snapshot.Model;
                SnapshotsApplied++;
            }
            _applied.Add(message);
        }
    }

    public bool AreSame(IControlModel local, IControlModel stored)
        => ProjectStateHash.Compute((ProjectModel)local) == ProjectStateHash.Compute((ProjectModel)stored);
}
