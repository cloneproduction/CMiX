// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.UI.Popups;
using CMiX.UI.Popups.Placement;

namespace CMiX.Studio.Avalonia.Views
{
    // The one Add panel of the tree. Open puts it beside the cursor row.
    internal sealed class TreeAddBeside : TreeBehavior
    {
        private ProjectTree? tree;

        private bool openedBesideTheCursor;

        protected override void OnWatch(ProjectTree attached)
        {
            tree = attached;
            Context.PanelAdd.Closed += OnAddPanelClosed;
        }

        protected override void OnUnwatch()
        {
            Context.PanelAdd.Closed -= OnAddPanelClosed;
            Context.PanelAdd.Close();
            openedBesideTheCursor = false;
            tree = null;
        }

        public void Open()
        {
            var addPanel = Context.PanelAdd;
            if (tree?.CursorNode is not { } node || Context.Rows.RowOf(node) is not { } row || TopLevel.GetTopLevel(row) == null)
                return;

            var options = new PanelAddOptions(PanelAdd.Title) { ShowsTip = true };
            addPanel.Open(PopupPlace.BesideRow, PopupAnchor.Row(row, row.Box), tree.GetAddGroups(node), options);
            openedBesideTheCursor = addPanel.IsOpen;
        }

        // A panel beside the cursor row is a leaf of the tree, so the cursor row takes the focus back.
        private void OnAddPanelClosed(object? sender, EventArgs e)
        {
            if (!openedBesideTheCursor)
                return;

            openedBesideTheCursor = false;
            if (tree?.CursorNode is { } cursor)
                Part<TreeFocusKeeper>().FocusRowLater(cursor, DispatcherPriority.Input);
        }
    }
}
