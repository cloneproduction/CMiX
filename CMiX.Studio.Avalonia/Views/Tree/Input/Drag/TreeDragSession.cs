// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Input;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Tree.Input.Scroll;

namespace CMiX.Studio.Avalonia.Views.Tree.Input.Drag;

// The running drag of an entry of the tree: its candidates, the look of the entries, the near card and the note.
internal sealed class TreeDragSession : TreeBehavior
{
    private readonly TreePick pick = new(TreeDragNumbers.Default);

    private ProjectTree? tree;
    private TreeDrag? drag;
    private TreeDragScreen? screen;
    private TreePoint lastPoint = new(0, 0);
    private IReadOnlyList<TreeCardOpenState> openBefore = [];
    private TreeSlot? keyedSlot;
    private readonly List<TreeNode> openedByDrag = [];

    public event EventHandler? Began;

    public event EventHandler? Ended;

    public bool IsRunning => drag is not null;

    public TreePick Pick => pick;

    internal TreeDrag? Drag => drag;

    // The slot of the entry itself moves nothing, so it is no drop place.
    public bool HasDropPlace => drag is { Look: not null } running && !running.IsAtItsOwnPlace();

    private PanelTreeEntries Entries => Context.Entries;

    private TreeDragScreen Screen => screen ??= new TreeDragScreen(Context.Scroller, Context.DragNote);

    private TreeDragRest Rest => Part<TreeDragRest>();

    protected override void OnWatch(ProjectTree attached)
    {
        tree = attached;
        Rest.Rested += OnRested;
        Entries.Rebuilt += OnEntriesRebuilt;
    }

    protected override void OnUnwatch()
    {
        Cancel();
        Rest.Rested -= OnRested;
        Entries.Rebuilt -= OnEntriesRebuilt;
        tree = null;
    }

    public void Begin(TreeNode node, TreePress press)
    {
        if (drag is not null || tree is not { } dragged)
            return;

        drag = TreeDrag.Start(dragged, Entries.ShownSnapshot(), node, press, pick, Entries.Sizes);
        openBefore = drag.Nodes.Nodes.Select(TreeCardOpenState.Of).ToArray();
        dragged.Drag.BeginDrag(drag.Nodes.Nodes);
        Screen.ShowMoveCursor();
        Context.Owner.Classes.Set(PanelProjectTree.DraggingClass, true);
        Began?.Invoke(this, EventArgs.Empty);
    }

    public void Track(TreePoint point)
    {
        lastPoint = point;
        keyedSlot = null;
        var shown = drag?.Look;
        if (drag is not { } dragging || dragging.PickAt(point) is not { } look)
        {
            Entries.ShowLiveTree();
            Rest.Rest(null);
            Screen.ShowNote(null);
            return;
        }

        if (!ReferenceEquals(look, shown))
            Entries.ShowDrag(look);

        var near = TreeNearCard.Of(look, dragging.Press, point);
        Rest.Rest(near);
        Screen.ShowNote(NoteOf(look, near));
    }

    public void TrackPointer(Point inScroller)
    {
        Track(Context.ToEntries(inScroller));
        Part<TreeAutoScroll>().Track(inScroller.Y);
    }

    public void ScrollByWheel(PointerWheelEventArgs e)
    {
        Part<TreeAutoScroll>().ScrollByWheel(TreeAutoScroll.WheelSteps(e));
        e.Handled = true;
    }

    // The near card of a key waits for the key Tree.Expand: a rest needs the pointer.
    public void ShowCandidate(TreeCandidate candidate)
    {
        var shown = drag?.Look;
        if (drag?.PickCandidate(candidate) is not { } look)
            return;

        keyedSlot = candidate.Slot;
        Rest.Rest(null);
        if (!ReferenceEquals(look, shown))
            Entries.ShowDrag(look);

        Screen.ShowNote(NoteOf(look, KeyNearCard()));
    }

    private TreeNode? KeyNearCard() =>
        keyedSlot is not null && drag is { Look: { } look } keyed ? TreeNearCard.OfKey(look, keyed.Press) : null;

    private string NoteOf(TreeDragLook look, TreeNode? near) =>
        TreeDragNote.WithNearCard(look, near, tree?.Shortcuts[ShortcutCommands.TreeExpand]?.ToString());

    private void OnRested(object? sender, EventArgs e) => OpenNearCard();

    // The timer and the key Tree.Expand open the card. It stays open after the drop and after a cancel.
    public void OpenNearCard()
    {
        var card = Rest.TakeResting() ?? KeyNearCard();
        if (drag is null || card is null)
            return;

        openedByDrag.Add(card);
        SetOpen(card, true);
    }

    // The key Tree.Expand: it opens the near card, else it closes the card of the landing place when this drag opened it.
    public void ToggleNearCard()
    {
        if (Rest.RestingNode is not null || KeyNearCard() is not null)
        {
            OpenNearCard();
            return;
        }

        if (OpenedCardOfTheLandingPlace() is not { } card)
            return;

        openedByDrag.Remove(card);
        SetOpen(card, false);
    }

    // The innermost card on the path of the holder that this drag opened. A card open before the drag stays open.
    private TreeNode? OpenedCardOfTheLandingPlace()
    {
        for (var node = drag?.Look?.HolderNode; node is not null; node = node.Parent)
            if (openedByDrag.Contains(node))
                return node;
        return null;
    }

    private void SetOpen(TreeNode card, bool isOpen)
    {
        if (drag is null || tree is null)
            return;

        card.IsExpanded = isOpen;
        Entries.ApplyTreeChanges();
    }

    // The places follow each change of the tree. A drag of an item that left the project ends.
    private void OnEntriesRebuilt(object? sender, EventArgs e)
    {
        if (drag is not { } running)
            return;

        if (running.Nodes.Nodes.Any(node => !TreeWalk.IsInTree(node)))
        {
            Cancel();
            return;
        }

        running.MakeCandidates(Entries.ShownSnapshot());
        ShowAgain(running);
    }

    // The mark of a key stays at its target. When the target left, it goes to the nearest place.
    private void ShowAgain(TreeDrag made)
    {
        if (keyedSlot is not { } slot || made.Look is not { } shown || made.Candidates.Count == 0)
        {
            Track(lastPoint);
            return;
        }

        var kept = made.Candidates.FirstOrDefault(candidate => ReferenceEquals(candidate.Slot.Target, slot.Target) && candidate.Slot.Position == slot.Position);
        ShowCandidate(kept ?? pick.Nearest(made.Candidates, made.Press, pick.PointerAt(shown.Candidate.Place, made.Press)));
    }

    public void Drop()
    {
        // A rebuild that waits can move the place or end the drag.
        Entries.ApplyTreeChanges();
        if (!HasDropPlace || drag is not { Look: { } look } ended || tree is not { } project)
            return;

        var dropping = Part<TreeDroppedEntries>().Start(project, ended.Nodes, look.Candidate.Slot, openBefore);
        Finish();
        Part<TreeDroppedEntries>().Show(dropping);
    }

    public void DropOrCancel()
    {
        Entries.ApplyTreeChanges();
        if (HasDropPlace)
            Drop();
        else
            Cancel();
    }

    // Every entry goes back to its place, and nothing moves.
    public void Cancel()
    {
        if (drag is not null)
            Finish();
    }

    private void Finish()
    {
        drag = null;
        openBefore = [];
        keyedSlot = null;
        openedByDrag.Clear();
        Rest.Rest(null);
        Part<TreeAutoScroll>().Stop();
        Entries.ShowLiveTree();
        Screen.ShowNote(null);
        tree?.Drag.EndDrag();
        Screen.RestoreCursor();
        Context.Owner.Classes.Set(PanelProjectTree.DraggingClass, false);
        Ended?.Invoke(this, EventArgs.Empty);
    }
}
