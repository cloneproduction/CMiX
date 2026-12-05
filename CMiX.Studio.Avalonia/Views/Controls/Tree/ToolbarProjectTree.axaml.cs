// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;

namespace CMiX.Studio.Avalonia.Views.Controls.Tree
{
    // A press on the + button opens the Add panel of the tree under it (see PopupPressDrag.Opens).
    public partial class ToolbarProjectTree : UserControl
    {
        public ToolbarProjectTree()
        {
            InitializeComponent();
        }

        // The one Add panel of the tree that holds the toolbar, so the key hints of the tree see it.
        internal PanelAdd? Panel => this.FindAncestorOfType<PanelProjectTree>()?.Context.PanelAdd;

        private void OnAddClick(object? sender, RoutedEventArgs e)
        {
            if (DataContext is not ProjectTree tree || Panel is not { } panel)
                return;

            panel.Open(PopupPlace.UnderButton, PopupAnchor.Button(addButton), tree.GetAddGroups(tree.TargetNode), new PanelAddOptions(PanelAdd.Title) { ShowsSearch = false });
        }
    }
}
