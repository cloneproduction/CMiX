// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.ExceptionServices;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs.Visibility;
using CMiX.Foundation;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Undo;

namespace CMiX.Core.Networking;

// Syncs the running Project. A message goes to the control that answers to its id.
public sealed class ProjectSyncTarget : ISyncTarget
{
    private readonly Project _project;
    private readonly UndoManager _undoManager;
    private readonly ControlRegistry _registry;
    private readonly ChangeOrigins _origins;
    private readonly VisibilityProcessor _visibility;

    public ProjectSyncTarget(Project project, UndoManager undoManager, ControlRegistry registry, ChangeOrigins origins, VisibilityProcessor visibility)
    {
        _project = project;
        _undoManager = undoManager;
        _registry = registry;
        _origins = origins;
        _visibility = visibility;
    }

    public IControlModel Capture() => _project.ToModel();

    // A snapshot apply sends no message and records no step. The clear of the stack comes last.
    public void ApplySnapshot(IControlModel model)
    {
        using (_origins.Enter(ChangeOrigin.Load))
        using (_visibility.Hold())
        {
            _project.ApplySnapshot((ProjectModel)model);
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

        if (message is MessageTransaction transaction)
        {
            ApplyAll(transaction.Messages);
            return;
        }

        using (_origins.Enter(ChangeOrigin.Peer))
            _registry.Find(message.ID)?.Receive(message);
    }

    // A part that throws does not stop the parts after it. The first error comes at the end.
    private void ApplyAll(IReadOnlyList<IMessage> messages)
    {
        ExceptionDispatchInfo firstError = null;

        foreach (var message in messages)
        {
            try
            {
                Apply(message);
            }
            catch (Exception ex)
            {
                firstError ??= ExceptionDispatchInfo.Capture(ex);
            }
        }

        firstError?.Throw();
    }

    public bool AreSame(IControlModel local, IControlModel stored)
        => ProjectStateHash.Compute((ProjectModel)local) == ProjectStateHash.Compute((ProjectModel)stored);
}
