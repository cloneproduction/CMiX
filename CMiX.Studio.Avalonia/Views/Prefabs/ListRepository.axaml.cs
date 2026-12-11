// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.UI.VisualTree;

namespace CMiX.Studio.Avalonia.Views.Prefabs
{
    public partial class ListRepository : ListPrefab
    {
        public ListRepository()
        {
            InitializeComponent();
            detailList.ContainerPrepared += (_, e) => ContextMenuPrefab.AttachTo(e.Container, EntryMenu);
        }

        // The menu of the entries. None, the default, gives them no menu.
        public static readonly StyledProperty<EntryMenuKind> EntryMenuProperty =
            AvaloniaProperty.Register<ListRepository, EntryMenuKind>(nameof(EntryMenu));
        public EntryMenuKind EntryMenu
        {
            get => GetValue(EntryMenuProperty);
            set => SetValue(EntryMenuProperty, value);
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
