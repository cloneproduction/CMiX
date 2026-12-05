// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Controls.Tree;

namespace CMiX.Studio.Avalonia.Views
{
    // The focus after a press in the tree: a press beside the entries focuses the cursor entry, an entry button gives the focus back.
    internal sealed class TreePressFocus : TreeBehavior
    {
        private sealed record FocusBefore(IInputElement? Control);

        private ProjectTree? tree;

        private bool pressWasBesideEntries;

        private FocusBefore? focusBeforeEntryButton;

        protected override void OnWatch(ProjectTree attached) => tree = attached;

        protected override void OnUnwatch()
        {
            pressWasBesideEntries = false;
            focusBeforeEntryButton = null;
            tree = null;
        }

        public void BeginPress() => focusBeforeEntryButton = null;

        public void RememberFocusBeforeEntryButton() => focusBeforeEntryButton = new FocusBefore(Context.Focus.FocusedControl());

        public void FocusCursorEntryAfterPress() => pressWasBesideEntries = true;

        // A toggle cannot take the focus, so the focus goes back to the control before the press, else to the cursor entry.
        public void EndPress()
        {
            if (pressWasBesideEntries)
            {
                pressWasBesideEntries = false;
                if (tree?.CursorNode is { } cursor)
                    Part<TreeFocusKeeper>().FocusEntryLater(cursor, DispatcherPriority.Input);
                return;
            }

            if (focusBeforeEntryButton is not { } before)
                return;

            focusBeforeEntryButton = null;
            var focus = Context.Focus;
            if (ReferenceEquals(focus.FocusedControl(), before.Control))
                return;

            if (before.Control is InputElement { IsEffectivelyVisible: true } control && focus.IsInPanel(control) && control.GetVisualRoot() != null)
                control.Focus(control is EntryTree ? NavigationMethod.Tab : NavigationMethod.Unspecified);
            else if (tree?.CursorNode is { } cursor)
                Context.Entries.EntryOf(cursor)?.Focus(NavigationMethod.Tab);
        }
    }
}
