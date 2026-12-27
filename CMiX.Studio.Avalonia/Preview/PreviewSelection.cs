// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Specialized;
using System.ComponentModel;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Tree;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Preview;

// Writes the selected item of the tree to Project.PreviewItem. While the pin is on, a selection writes nothing.
// A row with no item, as a source row, keeps the preview item.
public sealed partial class PreviewSelection : ObservableObject
{
    private readonly Project project;
    private readonly ProjectTree tree;
    private readonly ControlRepository repository;

    public PreviewSelection(Project project, ProjectTree tree, ControlRepository repository)
    {
        this.project = project;
        this.tree = tree;
        this.repository = repository;
        tree.PropertyChanged += OnTreeChanged;
        project.PreviewItem.PropertyChanged += OnPreviewItemChanged;
        repository.Controls.CollectionChanged += OnControlsChanged;
    }

    // A pin that turns off shows the selected item again.
    [ObservableProperty]
    private bool isPinned;

    // The item that the Preview shows, or null. The header of the Preview shows its name.
    public IPrefab? Item => repository.GetControl(project.PreviewItem.Value) as IPrefab;

    partial void OnIsPinnedChanged(bool value)
    {
        if (!value)
            WriteSelected();
    }

    private void OnTreeChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ProjectTree.SelectedNode) && !IsPinned)
            WriteSelected();
    }

    private void WriteSelected()
    {
        if (tree.SelectedNode?.Item is { } item)
            project.PreviewItem.Value = item.ID;
    }

    private void OnPreviewItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GenericValue<Guid>.Value))
            OnPropertyChanged(nameof(Item));
    }

    // A removed item cannot show, so the Preview shows nothing. An undo of an add then gives back the saved project.
    private void OnControlsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add)
            return;

        if (project.PreviewItem.Value != Guid.Empty && repository.GetControl(project.PreviewItem.Value) is null)
            project.PreviewItem.Value = Guid.Empty;
    }
}
