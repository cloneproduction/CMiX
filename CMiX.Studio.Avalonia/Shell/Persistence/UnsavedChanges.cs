// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Persistence;

namespace CMiX.Studio.Avalonia.Shell.Persistence;

// Tells whether the project differs from the last time it was saved, opened or started new.
// It compares the fingerprint of the whole project, so any change that a file would keep counts.
// The selected item of each list is the exception: a click in the tree is no change.
public sealed class UnsavedChanges
{
    private readonly Project _project;
    private string? _savedFingerprint;

    public UnsavedChanges(Project project)
    {
        _project = project;
    }

    // Before the first MarkSaved the project counts as changed.
    public bool HasChanges => _savedFingerprint != ProjectStateHash.ComputeWithoutSelection(_project);

    // The hash of the saved state. Null: the project counts as changed.
    public string? SavedFingerprint => _savedFingerprint;

    public void MarkSaved() => _savedFingerprint = ProjectStateHash.ComputeWithoutSelection(_project);

    // The model that was just written is the saved state, so the project is not traversed again.
    public void MarkSaved(ProjectModel written) => _savedFingerprint = ProjectStateHash.ComputeWithoutSelection(written);

    // The project counts as changed until the next MarkSaved.
    public void MarkUnsaved() => _savedFingerprint = null;
}
