// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Networking.Messages;
using CMiX.Core.Transactions;
using CMiX.Core.Undo;

namespace CMiX.Core.Networking
{
    // Syncs the running Project. A message goes to the control that answers to its id.
    public sealed class ProjectSyncTarget : ISyncTarget
    {
        private readonly Project _project;
        private readonly UndoManager _undoManager;
        private readonly ControlRegistry _registry;
        private readonly ChangeOrigins _origins;

        public ProjectSyncTarget(Project project, UndoManager undoManager, ControlRegistry registry, ChangeOrigins origins)
        {
            _project = project;
            _undoManager = undoManager;
            _registry = registry;
            _origins = origins;
        }

        public ProjectModel Capture() => (ProjectModel)_project.ToModel();

        // A snapshot apply sends no message and records no step. The clear of the stack comes last.
        public void ApplySnapshot(ProjectModel model)
        {
            using (_origins.Enter(ChangeOrigin.Load))
            {
                _project.ApplySnapshot(model);
                _undoManager.Clear();
            }
        }

        public void Apply(IMessage message)
        {
            if (message is MessageProjectSnapshot snapshot)
            {
                ApplySnapshot(snapshot.Model);
                return;
            }

            using (_origins.Enter(ChangeOrigin.Peer))
                _registry.Find(message.ID)?.Receive(message);
        }
    }
}
