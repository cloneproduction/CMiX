// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Tree.Input.Drag;

namespace CMiX.Studio.Avalonia.Views.Tree.Input.Focus
{
    // A press selects the node of an entry: Ctrl toggles, Shift selects from the anchor, middle click also inspects, and a plain press in a selection waits for the release so a drag can take all.
    internal sealed class TreeEntryClick : TreeBehavior
    {
        private ProjectTree? tree;
        private TreeNode? pressedInSelection;

        private TreePressFocus PressFocus => Part<TreePressFocus>();

        protected override void OnWatch(ProjectTree attached)
        {
            tree = attached;
            Context.Scroller.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel);
            Context.Scroller.AddHandler(InputElement.PointerPressedEvent, OnPointerPressedDone, RoutingStrategies.Bubble, handledEventsToo: true);
            Context.Scroller.AddHandler(InputElement.PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
            Part<TreeDragSession>().Began += OnDragBegan;
        }

        protected override void OnUnwatch()
        {
            Context.Scroller.RemoveHandler(InputElement.PointerPressedEvent, OnPointerPressed);
            Context.Scroller.RemoveHandler(InputElement.PointerPressedEvent, OnPointerPressedDone);
            Context.Scroller.RemoveHandler(InputElement.PointerReleasedEvent, OnPointerReleased);
            Part<TreeDragSession>().Began -= OnDragBegan;
            pressedInSelection = null;
            tree = null;
        }

        private void OnPointerPressedDone(object? sender, PointerPressedEventArgs e) => PressFocus.EndPress();

        private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            pressedInSelection = null;
            PressFocus.BeginPress();
            if (tree is null)
                return;

            var properties = e.GetCurrentPoint(Context.Entries).Properties;
            if (properties.IsMiddleButtonPressed)
                InspectByMiddleClick(tree, e);
            else if (properties.IsLeftButtonPressed)
                SelectByLeftClick(tree, e);
        }

        private static void InspectByMiddleClick(ProjectTree clicked, PointerPressedEventArgs e)
        {
            if (IsEditor(e.Source) || EntryTree.Of(e.Source) is not { DataContext: TreeNode node })
                return;

            clicked.SelectByClick(node);
            clicked.Inspect(node);
            e.Handled = true;
        }

        private void SelectByLeftClick(ProjectTree clicked, PointerPressedEventArgs e)
        {
            if (IsEditor(e.Source))
            {
                if (HasAncestor<ToggleButton>(e.Source))
                    PressFocus.RememberFocusBeforeEntryButton();
                return;
            }

            var entry = EntryTree.Of(e.Source);
            if (entry?.DataContext is not TreeNode node)
            {
                PressBesideEntries(clicked);
                return;
            }

            var keys = new TreeEntryPressKeys(e.KeyModifiers.HasFlag(KeyModifiers.Control), e.KeyModifiers.HasFlag(KeyModifiers.Shift));
            var action = TreeEntryPressRule.ActionOf(keys, entry.PressPartOf(e.Source));
            if (action == TreeEntryPressAction.Select)
                SelectByPress(clicked, node);
            else if (action == TreeEntryPressAction.AddOrRemove)
                clicked.AddOrRemoveFromSelection(node);
            else if (action == TreeEntryPressAction.SelectRange)
                clicked.SelectRange(node, Context.Entries.ShownNodes());
            else if (action == TreeEntryPressAction.Stop)
                e.Handled = true;
        }

        private void SelectByPress(ProjectTree clicked, TreeNode node)
        {
            if (clicked.IsOneOfSeveralSelected(node))
                pressedInSelection = node;
            else
                clicked.SelectByClick(node);
        }

        // A drag took the press, so the selection stays.
        private void OnDragBegan(object? sender, EventArgs e) => pressedInSelection = null;

        private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            var pressed = pressedInSelection;
            pressedInSelection = null;
            if (pressed is not null && tree is not null && !Part<TreeDragSession>().IsRunning)
                tree.SelectByClick(pressed);
        }

        // The focus moves after the press, because the default handling of the press would take it back.
        private void PressBesideEntries(ProjectTree clicked)
        {
            clicked.EnsureCursor();
            if (clicked.CursorNode is not null)
                PressFocus.FocusCursorEntryAfterPress();
        }

        internal static bool IsEditor(object? source) => HasAncestor<ToggleButton>(source) || HasAncestor<TextBox>(source);

        // The source itself counts.
        internal static bool HasAncestor<T>(object? source) where T : Visual =>
            (source as Visual)?.FindAncestorOfType<T>(includeSelf: true) is not null;
    }
}
