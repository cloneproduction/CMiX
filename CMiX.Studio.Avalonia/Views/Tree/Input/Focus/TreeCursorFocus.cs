// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.VisualTree;

namespace CMiX.Studio.Avalonia.Views.Tree.Input.Focus;

// Keeps the focus on the cursor entry while the focus is in the entries of the tree. PanelFocusCycle gives a lost focus back.
internal sealed class TreeCursorFocus : TreeBehavior
{
    private ProjectTree? tree;

    protected override void OnWatch(ProjectTree attached)
    {
        tree = attached;
        tree.Selection.PropertyChanged += OnTreePropertyChanged;
        Context.Entries.LayoutUpdated += OnLayoutUpdated;
    }

    protected override void OnUnwatch()
    {
        Context.Entries.LayoutUpdated -= OnLayoutUpdated;
        if (tree is not null)
            tree.Selection.PropertyChanged -= OnTreePropertyChanged;
        tree = null;
    }

    // The entry of a new item is made after the change, so the focus moves later.
    private void OnTreePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TreeSelection.TargetNode))
            Context.Lifetime.Post(FocusCursorEntry, DispatcherPriority.Input);
    }

    private void FocusCursorEntry()
    {
        if (tree?.Selection.TargetNode is not { } node || !IsFocusOnEntryOrScroller())
            return;

        if (Context.Entries.EntryOf(node) is { IsFocused: false } entry)
            entry.Focus(NavigationMethod.Tab);
    }

    // A text box in an entry, as in a rename, keeps the focus.
    private bool IsFocusOnEntryOrScroller()
    {
        var focused = Context.Focus.FocusedControl();
        if (ReferenceEquals(focused, Context.Scroller))
            return true;

        return focused is EntryTree entry && VisualContainment.Contains(Context.Owner, entry);
    }

    // Only an empty tree takes the focus on its scroller. The first entry then gets the focus from it.
    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        var scroller = Context.Scroller;
        var isEmpty = !Context.Entries.Controls.RealizedEntries.Any();
        if (scroller.Focusable == isEmpty)
            return;

        scroller.Focusable = isEmpty;
        if (scroller.IsFocused)
            Context.Lifetime.Post(() => Part<TreeScreenRequests>().FocusTree(), DispatcherPriority.Input);
    }

    public void FocusEntry(TreeNode node)
    {
        if (Context.Entries.EntryOf(node) is not { } entry)
            return;

        entry.Focus(NavigationMethod.Tab);
        entry.BringIntoView();
    }

    public void FocusEntryLater(TreeNode node, DispatcherPriority priority) => Context.Lifetime.Post(() => FocusEntry(node), priority);
}
