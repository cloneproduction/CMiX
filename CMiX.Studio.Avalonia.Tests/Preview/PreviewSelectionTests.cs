// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Preview;

// The Studio writes the selected item of the tree to the preview item of the project.
public class PreviewSelectionTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    // The selected item of each list is saved in the project, so the rows of this test are the selected items of their lists.
    [AvaloniaFact]
    public void SelectedNode_TheSelectedItemOfItsList_GivesNoUnsavedChanges()
    {
        var screen = TreeMainScreen.Show(windows, layers: 2);
        var changes = screen.Provider.GetRequiredService<UnsavedChanges>();
        var preview = screen.ViewModel.Project.PreviewItem;
        var selectedLayer = screen.Composition.LayerManager.ManagerData.SelectedIndex;
        screen.Tree.Selection.SelectedNode = screen.CompositionNode;
        TestServiceProviderFactory.Pump();
        changes.MarkSaved();

        screen.Tree.Selection.SelectedNode = screen.LayerNode(selectedLayer);
        TestServiceProviderFactory.Pump();

        Assert.Equal(screen.Layer(selectedLayer).ID, preview.Value);
        Assert.False(changes.HasChanges);

        screen.Tree.Selection.SelectedNode = screen.CompositionNode;
        TestServiceProviderFactory.Pump();

        Assert.Equal(screen.Composition.ID, preview.Value);
        Assert.False(changes.HasChanges);
    }

    [AvaloniaFact]
    public void RemoveItem_ThePinnedPreviewItem_ClearsIt()
    {
        var screen = TreeMainScreen.Show(windows, layers: 2);
        var selection = screen.ViewModel.PreviewSelection;
        var preview = screen.ViewModel.Project.PreviewItem;
        screen.Tree.Selection.SelectedNode = screen.LayerNode(0);
        TestServiceProviderFactory.Pump();
        selection.IsPinned = true;
        Assert.Same(screen.Layer(0), selection.Item);

        screen.Composition.LayerManager.Edits.RemoveItem(screen.Layer(0));
        TestServiceProviderFactory.Pump();

        Assert.Equal(Guid.Empty, preview.Value);
        Assert.Null(selection.Item);

        // The second call pins the next item, so the Preview shows an item again before the remove.
        selection.IsPinned = false;
        screen.Tree.Selection.SelectedNode = screen.LayerNode(0);
        TestServiceProviderFactory.Pump();
        selection.IsPinned = true;
        Assert.Equal(screen.Layer(0).ID, preview.Value);
        Assert.Same(screen.Layer(0), selection.Item);

        screen.Composition.LayerManager.Edits.RemoveItem(screen.Layer(0));
        TestServiceProviderFactory.Pump();

        Assert.Equal(Guid.Empty, preview.Value);
        Assert.Null(selection.Item);
    }
}
