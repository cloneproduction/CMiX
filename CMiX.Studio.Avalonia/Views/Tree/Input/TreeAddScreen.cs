// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Views.Tree.Input.Scroll;

namespace CMiX.Studio.Avalonia.Views.Tree.Input;

// Shows the place of the highlighted entry of the Add menu in the tree, and scrolls the tree to it.
internal sealed class TreeAddScreen : TreeBehavior
{
    private ProjectTree? tree;
    private TreeMenus? menus;
    private bool wasOpen;
    private bool isRevealPosted;

    protected override void OnWatch(ProjectTree watched)
    {
        tree = watched;
        menus = Part<TreeMenus>();
        menus.ShownPlaceChanged += OnShownPlaceChanged;
        Context.Entries.Surfaces.AddLineSource = menus.ShownAddLine;
    }

    protected override void OnUnwatch()
    {
        if (menus is not null)
            menus.ShownPlaceChanged -= OnShownPlaceChanged;
        menus = null;
        tree = null;
        wasOpen = false;
        // A detached view drops its posts.
        isRevealPosted = false;
        Context.Entries.Surfaces.AddLineSource = null;
        Context.Entries.ShowAddLine();
    }

    private void OnShownPlaceChanged(object? sender, EventArgs e)
    {
        Context.Entries.ShowAddLine();

        var isOpen = menus!.IsAddOpen;
        if (isOpen && !wasOpen)
            Context.Lifetime.Post(RevealTarget, DispatcherPriority.Loaded);
        else if (isOpen)
            PostRevealLine();
        wasOpen = isOpen;
    }

    private void RevealTarget()
    {
        if (tree?.Selection.TargetNode is { } target)
            Part<TreeEntryReveal>().RevealEntry(target);
    }

    // The selection of a new row scrolls to the row in a post, so the line comes after it.
    private void PostRevealLine()
    {
        if (isRevealPosted)
            return;

        isRevealPosted = true;
        Context.Lifetime.Post(RevealLine, DispatcherPriority.Loaded);
    }

    private void RevealLine()
    {
        isRevealPosted = false;
        if (menus?.IsAddOpen == true)
            Part<TreeEntryReveal>().RevealAddLine();
    }
}
