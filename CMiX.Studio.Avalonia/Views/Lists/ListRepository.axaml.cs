// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.UI.VisualTree;

namespace CMiX.Studio.Avalonia.Views.Lists
{
    public partial class ListRepository : ListShell
    {
        public ListRepository()
        {
            InitializeComponent();
            detailList.ContainerPrepared += (_, e) => ContextMenuPrefab.AttachTo(e.Container, RowMenu);
        }

        // The menu of the rows. None, the default, gives them no menu.
        public static readonly StyledProperty<RowMenuKind> RowMenuProperty =
            AvaloniaProperty.Register<ListRepository, RowMenuKind>(nameof(RowMenu));
        public RowMenuKind RowMenu
        {
            get => GetValue(RowMenuProperty);
            set => SetValue(RowMenuProperty, value);
        }

        public static readonly StyledProperty<Control?> EditingPanelProperty =
            LogicalPanelContent.Register<ListRepository>(nameof(EditingPanel));
        public Control? EditingPanel
        {
            get => GetValue(EditingPanelProperty);
            set => SetValue(EditingPanelProperty, value);
        }
    }
}
