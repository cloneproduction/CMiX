// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Views.Tree.Input.Focus;

// Puts the focus on an entry of the tree. PanelFocusCycle gives a lost focus back.
internal sealed class TreeFocusKeeper : TreeBehavior
{
    protected override void OnWatch(ProjectTree attached) => Context.Entries.LayoutUpdated += OnLayoutUpdated;

    protected override void OnUnwatch() => Context.Entries.LayoutUpdated -= OnLayoutUpdated;

    // Only an empty tree takes the focus on its scroller. The first entry then gets the focus from it.
    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        var scroller = Context.Scroller;
        var isEmpty = !Context.Entries.RealizedEntries.Any();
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
