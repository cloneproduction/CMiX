// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Tree.Input.Focus;
using CMiX.UI.Modes;
using CMiX.UI.Entries;

namespace CMiX.Studio.Avalonia.Views.Tree.Input.Drag
{
    // The pointer drag of an entry of the tree. The scroller captures the pointer, so the moves and the release come on every platform.
    internal sealed class TreeEntryDrag : TreeBehavior, IModeTemporary
    {
        private ProjectTree? tree;
        private PressedEntry? pressed;
        private IPointer? pointer;
        private Point lastInScroller;
        private PressEndsMode? pressEnds;

        public bool IsDragging => pointer is not null;

        public bool IsInMode => IsDragging;

        internal TreeDrag? Drag => Session.Drag;

        private PanelTreeEntries Entries => Context.Entries;

        private ScrollViewer Scroller => Context.Scroller;

        private TreeDragSession Session => Part<TreeDragSession>();

        protected override void OnWatch(ProjectTree attached)
        {
            tree = attached;
            Session.Ended += OnSessionEnded;
            Scroller.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Bubble, handledEventsToo: true);
            Scroller.AddHandler(InputElement.PointerMovedEvent, OnPointerMoved, RoutingStrategies.Bubble, handledEventsToo: true);
            Scroller.AddHandler(InputElement.PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Bubble, handledEventsToo: true);
            Scroller.AddHandler(InputElement.PointerCaptureLostEvent, OnPointerCaptureLost);
            Scroller.AddHandler(InputElement.PointerWheelChangedEvent, OnPointerWheel, RoutingStrategies.Tunnel);
            Scroller.ScrollChanged += OnScrollChanged;
        }

        protected override void OnUnwatch()
        {
            Cancel();
            Scroller.RemoveHandler(InputElement.PointerPressedEvent, OnPointerPressed);
            Scroller.RemoveHandler(InputElement.PointerMovedEvent, OnPointerMoved);
            Scroller.RemoveHandler(InputElement.PointerReleasedEvent, OnPointerReleased);
            Scroller.RemoveHandler(InputElement.PointerCaptureLostEvent, OnPointerCaptureLost);
            Scroller.RemoveHandler(InputElement.PointerWheelChangedEvent, OnPointerWheel);
            Scroller.ScrollChanged -= OnScrollChanged;
            Session.Ended -= OnSessionEnded;
            tree = null;
        }

        public void Cancel()
        {
            pressed = null;
            if (IsDragging)
                Session.Cancel();
        }

        public void CancelMode() => Cancel();

        public void CommitMode() => Session.DropOrCancel();

        // A press that TreeEntryClick stopped, a Ctrl or Shift press that changes the selection, or a press on a part that EntryPressRules does not move from, starts no drag.
        private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            pressed = null;
            if (e.Handled || tree is not { } pressedTree || Session.IsRunning || Context.InputOwner != TreeInputOwner.None || !e.GetCurrentPoint(Entries).Properties.IsLeftButtonPressed
                || ChangesTheSelection(e.KeyModifiers) || TreeEntryClick.IsEditor(e.Source))
                return;

            if (EntryTree.Of(e.Source) is { DataContext: TreeNode node, Place: { } place } entry && EntryPressRules.DragMoves(entry.PressPartOf(e.Source)) && pressedTree.CanDrag(node))
                pressed = new PressedEntry(node, TreePress.At(PointOf(e), place));
        }

        // The scroller holds the pointer during a drag, so its own wheel scroll does not run.
        private void OnPointerWheel(object? sender, PointerWheelEventArgs e)
        {
            if (!IsDragging)
                return;

            Session.ScrollByWheel(e);
        }

        private void OnPointerMoved(object? sender, PointerEventArgs e)
        {
            lastInScroller = e.GetPosition(Scroller);
            if (IsDragging)
            {
                Session.TrackPointer(lastInScroller);
                return;
            }

            var point = Context.ToEntries(lastInScroller);
            if (pressed is { } press && Session.Pick.HasPassedThreshold(press.Press, point))
                Begin(press, e.Pointer, point);
        }

        private void Begin(PressedEntry press, IPointer captured, TreePoint point)
        {
            pressed = null;
            if (tree is { IsSearchActive: true })
                return;

            Session.Begin(press.Node, press.Press);
            if (!Session.IsRunning)
                return;

            pointer = captured;
            Context.InputOwner = TreeInputOwner.Drag;
            captured.Capture(Scroller);
            pressEnds = PressEndsMode.StartTakingClick(Context.Owner, this);
            Session.Track(point);
        }

        // The release can come at another point than the last move, so the place is read again.
        private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            pressed = null;
            if (!IsDragging)
                return;

            Session.Track(PointOf(e));
            Session.DropOrCancel();
        }

        // A scroll moves the entries under a pointer that stays still.
        private void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
        {
            if (IsDragging)
                Session.Track(Context.ToEntries(lastInScroller));
        }

        private void OnPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e) => Cancel();

        // The release of the capture comes back as a capture lost, which then does nothing.
        private void OnSessionEnded(object? sender, EventArgs e)
        {
            var captured = pointer;
            pointer = null;
            pressEnds?.Dispose();
            pressEnds = null;
            if (captured is not null)
                Context.InputOwner = TreeInputOwner.None;
            if (ReferenceEquals(captured?.Captured, Scroller))
                captured.Capture(null);
        }

        // Ctrl or Shift changes the selection instead of the card.
        public static bool ChangesTheSelection(KeyModifiers modifiers) => modifiers.HasFlag(KeyModifiers.Control) || modifiers.HasFlag(KeyModifiers.Shift);

        private TreePoint PointOf(PointerEventArgs e) => Context.ToEntries(e.GetPosition(Scroller));

        private sealed record PressedEntry(TreeNode Node, TreePress Press);
    }
}
