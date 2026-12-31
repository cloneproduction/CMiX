// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Views.Tree.Input.Scroll;

// Brings an entry into view. The entries have known places, so a reveal needs no frame hold.
internal sealed class TreeEntryReveal : TreeBehavior
{
    private ProjectTree? tree;

    // A selection by a program or a peer shows its entry.
    protected override void OnWatch(ProjectTree watched)
    {
        tree = watched;
        watched.Selection.PropertyChanged += OnTreeChanged;
    }

    protected override void OnUnwatch()
    {
        if (tree is not null)
            tree.Selection.PropertyChanged -= OnTreeChanged;
        tree = null;
    }

    public void RevealEntry(TreeNode node) => ShownEntryOf(node);

    // An entry under a closed card is not shown, so it gives null.
    public EntryTree? ShownEntryOf(TreeNode node)
    {
        var entries = Context.Entries;
        entries.ApplyTreeChanges();
        if (entries.EntryOf(node) is not { } entry)
            return null;

        // The entry takes its place after a change of the tree first, so the scroll goes to its new place.
        entries.UpdateLayout();
        entry.BringIntoView();
        entries.UpdateLayout();
        return entry;
    }

    // During a drag the entries show a candidate, so the place comes from its layout and not from an entry control.
    public void RevealPlace(TreePlace place)
    {
        Context.Scroller.UpdateLayout();
        Reveal(place.Y, place.EntryHeight);
    }

    // The line of the Add menu, with its label.
    public void RevealAddLine()
    {
        Context.Scroller.UpdateLayout();
        var line = Context.Entries.Surfaces.AddLine;
        if (line.IsVisible)
            Reveal(line.ShownBounds.Y, line.ShownBounds.Height);
    }

    // The smallest scroll that shows a part of the entries.
    private void Reveal(double y, double partHeight)
    {
        var scroller = Context.Scroller;
        var top = Context.Entries.Bounds.Y + y;
        var offset = scroller.Offset.Y;
        var height = scroller.Viewport.Height;
        var target = top < offset ? top : top + partHeight > offset + height ? top + partHeight - height : offset;
        Context.ScrollTo(target);
    }

    // The parents open first, so the reveal runs after the rebuild.
    public void RevealEntryToMiddle(TreeNode node) => Context.Lifetime.Post(() => BringEntryToMiddle(node), DispatcherPriority.Loaded);

    private void BringEntryToMiddle(TreeNode node)
    {
        var entries = Context.Entries;
        var scroller = Context.Scroller;
        entries.ApplyTreeChanges();
        if (entries.EntryOf(node) is not { Place: { } place } entry)
            return;

        if (Context.Owner.IsKeyboardFocusWithin)
            entry.Focus(NavigationMethod.Tab);

        scroller.UpdateLayout();
        var middle = entries.Bounds.Y + place.Y + place.EntryHeight / 2 - scroller.Viewport.Height / 2;
        Context.ScrollTo(middle);
    }

    private void OnTreeChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(TreeSelection.SelectedNode) || tree?.Selection.SelectedNode is not { } node || !tree.Selection.RevealsSelection)
            return;

        Context.Lifetime.Post(() => RevealSelected(node), DispatcherPriority.Loaded);
    }

    // Only the entry that is still selected comes into view.
    private void RevealSelected(TreeNode node)
    {
        if (ReferenceEquals(tree?.Selection.SelectedNode, node))
            RevealEntry(node);
    }
}
