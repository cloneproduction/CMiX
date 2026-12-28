// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Views.Tree.Input;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;

namespace CMiX.Studio.Avalonia.Views.Tree;

// A press on the + button opens the Add panel of the tree under it (see PopupPressDrag.Opens).
public partial class ToolbarProjectTree : UserControl
{
    public ToolbarProjectTree()
    {
        InitializeComponent();
    }

    private void OnAddClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is ProjectTree tree && this.FindAncestorOfType<PanelProjectTree>() is { } view)
            view.Context.Part<TreeMenus>().OpenAddUnderButton(tree, PopupAnchor.Button(addButton));
    }
}
