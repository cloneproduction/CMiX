// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Views.Tree;

// Posts a rebuild of the entries when the rows or the toggles of the view change.
internal sealed class TreeEntriesWatch
{
    private readonly TreeNodeWatch rows = new();
    private readonly TreeRebuildQueue rebuildQueue;
    private readonly TreeSurfaces surfaces;

    private TreeViewSettings? toggles;

    public TreeEntriesWatch(TreeRebuildQueue rebuildQueue, TreeSurfaces surfaces)
    {
        this.rebuildQueue = rebuildQueue;
        this.surfaces = surfaces;
    }

    public void Start(TreeViewSettings? settings)
    {
        rows.Changed += OnRowsChanged;
        rows.HiddenChanged += OnHiddenChanged;
        WatchToggles(settings);
    }

    public void Stop()
    {
        rows.Changed -= OnRowsChanged;
        rows.HiddenChanged -= OnHiddenChanged;
        WatchToggles(null);
        rows.Unwatch();
    }

    // Call again after each change of the rows.
    public void WatchRows(IEnumerable<TreeNode> roots) => rows.Watch(roots);

    // Leaves the toggles that it watched before.
    public void WatchToggles(TreeViewSettings? settings)
    {
        if (toggles is not null)
            toggles.PropertyChanged -= OnToggleChanged;

        toggles = settings;

        if (toggles is not null)
            toggles.PropertyChanged += OnToggleChanged;
    }

    private void OnRowsChanged(object? sender, EventArgs e) => rebuildQueue.Post();

    private void OnToggleChanged(object? sender, PropertyChangedEventArgs e) => rebuildQueue.Post();

    // With "Visible Only", a row that hides or shows leaves or joins the shown rows.
    private void OnHiddenChanged(object? sender, EventArgs e)
    {
        surfaces.ShowMarks();
        if (toggles is { ShowsVisibleOnly: true })
            rebuildQueue.Post();
    }
}
