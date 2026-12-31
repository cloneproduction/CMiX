// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Tree.Input.Drag;
using CMiX.Studio.Avalonia.Views.Tree.Input.Scroll;

namespace CMiX.Studio.Avalonia.Views.Tree.Input;

// The requests of the tree that the view answers. The tree asks only its active view, through the hooks of PanelProjectTree.
internal sealed class TreeScreenRequests : TreeBehavior
{
    private ProjectTree? tree;

    private PanelTreeEntries Entries => Context.Entries;

    private TreeEntryReveal Reveal => Part<TreeEntryReveal>();

    private TreeScrollAnchor ScrollAnchor => Part<TreeScrollAnchor>();

    protected override void OnWatch(ProjectTree watched) => tree = watched;

    protected override void OnUnwatch()
    {
        if (tree is null)
            return;

        ScrollAnchor.EndHold();
        tree = null;
    }

    public void AddAtTarget()
    {
        if (tree is { } active)
            Part<TreeMenus>().OpenAddAtTarget(active);
    }

    public void OpenMenuAtTarget()
    {
        if (tree is { } active)
            Part<TreeMenus>().OpenMenuAtTarget(active);
    }

    public void RevealEntry(TreeNode node) => Reveal.RevealEntryToMiddle(node);

    public void StartGrab(TreeNode node) => Part<TreeGrab>().Start(node);

    public void StartRename(TreeNode node) => Entries.EntryOf(node)?.StartRename();

    public void FocusTree() => FocusTarget()?.Focus(NavigationMethod.Tab);

    // The cursor entry, else the first entry. A tree with no entry gives its scroller (see TreeCursorFocus).
    public Control? FocusTarget()
    {
        if (tree is not { } active)
            return null;

        if (active.Selection.TargetNode is { } target && Entries.EntryOf(target) is { } entry)
            return entry;

        if (Entries.ShownNodes().FirstOrDefault() is { } first)
            return Entries.EntryOf(first);

        return Context.Scroller;
    }

    // The first entry in view cannot be the anchor, because it can close away under a parent.
    public void CollapseOthers()
    {
        if (tree is not { } active || active.Selection.TargetNode is not { } target)
            return;

        if (ScrollAnchor.CaptureEntry(target) is { } anchor)
        {
            ScrollAnchor.KeepStill(anchor, active.OpenCommands.CloseOtherEntries);
            return;
        }

        active.OpenCommands.CloseOtherEntries();
        Reveal.RevealEntry(target);
    }

    // The hook CloseEntriesInView of the view: the entry of the node stays still when it is in view, else the first entry in view.
    public void CloseEntriesInView(TreeNode? node, Func<IReadOnlyList<TreeNode>> close)
    {
        var anchor = (node is not null ? ScrollAnchor.CaptureEntry(node) : null) ?? ScrollAnchor.CaptureFirstEntryInView();
        ScrollAnchor.KeepStill(anchor, close);
    }
}
