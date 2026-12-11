// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.UI.VisualTree;

namespace CMiX.Studio.Avalonia.Views
{
    // The focus goes back to an entry of the tree after a rename or a move. TreePressFocus keeps it after a press.
    internal sealed class TreeFocusKeeper : TreeBehavior
    {
        private ProjectTree? tree;

        // Also true when the focus went from the tree to no control, so it can come back (see GiveTheFocusBack).
        private bool focusIsInTree;

        private bool focusCheckPosted;

        protected override void OnWatch(ProjectTree attached)
        {
            tree = attached;
            Context.Owner.AddHandler(InputElement.GotFocusEvent, OnGotFocusInTree, RoutingStrategies.Bubble, handledEventsToo: true);
            Context.Owner.AddHandler(InputElement.LostFocusEvent, OnLostFocusInTree, RoutingStrategies.Bubble, handledEventsToo: true);
            Context.Entries.LayoutUpdated += OnLayoutUpdated;
        }

        protected override void OnUnwatch()
        {
            Context.Owner.RemoveHandler(InputElement.GotFocusEvent, OnGotFocusInTree);
            Context.Owner.RemoveHandler(InputElement.LostFocusEvent, OnLostFocusInTree);
            Context.Entries.LayoutUpdated -= OnLayoutUpdated;
            focusCheckPosted = false;
            focusIsInTree = false;
            tree = null;
        }

        private void OnGotFocusInTree(object? sender, GotFocusEventArgs e) => focusIsInTree = true;

        // The next focus is known only after the event.
        private void OnLostFocusInTree(object? sender, RoutedEventArgs e)
        {
            var node = EntryTree.Of(e.Source)?.DataContext as TreeNode;
            Context.Lifetime.Post(() => GiveTheFocusBack(node), DispatcherPriority.Input);
        }

        // A rebuild takes away the entry that had the focus with no focus event, so the layout shows the lost focus.
        private void OnLayoutUpdated(object? sender, EventArgs e) => CheckTheLostFocus();

        private void CheckTheLostFocus()
        {
            if (!focusIsInTree || focusCheckPosted || FocusedElement() != null)
                return;

            focusCheckPosted = true;
            Dispatcher.UIThread.Post(() =>
            {
                focusCheckPosted = false;
                if (Context.Lifetime.IsAttached)
                    GiveTheFocusBack(null);
            }, DispatcherPriority.Input);
        }

        // A control that the user clicked keeps the focus.
        private void GiveTheFocusBack(TreeNode? node)
        {
            var owner = Context.Owner;
            if (FocusedElement() is { } focused)
            {
                focusIsInTree = focused is Visual visual && VisualContainment.Contains(owner, visual);
                return;
            }

            if (focusIsInTree && (node ?? EntryToFocus()) is { } target)
                Context.Entries.EntryOf(target)?.Focus(NavigationMethod.Tab);
        }

        // During a search, the filter can hide the selected entry, so the focus goes to the cursor entry.
        private TreeNode? EntryToFocus()
        {
            if (tree is { IsSearchActive: true })
                return tree.CursorNode;

            return tree?.SelectedNode;
        }

        public void FocusEntry(TreeNode node)
        {
            if (Context.Entries.EntryOf(node) is not { } entry)
                return;

            entry.Focus(NavigationMethod.Tab);
            entry.BringIntoView();
        }

        public void FocusEntryLater(TreeNode node, DispatcherPriority priority) => Context.Lifetime.Post(() => FocusEntry(node), priority);

        private IInputElement? FocusedElement() => TopLevel.GetTopLevel(Context.Owner)?.FocusManager?.GetFocusedElement();
    }
}
