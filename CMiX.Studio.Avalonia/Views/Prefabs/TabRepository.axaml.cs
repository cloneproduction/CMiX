// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using Avalonia;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.UI.VisualTree;

namespace CMiX.Studio.Avalonia.Views.Prefabs
{
    // A tab of PanelMainTabs: the ListRepository of a manager and the editor of its selected item.
    public partial class TabRepository : TabItem
    {
        public TabRepository()
        {
            InitializeComponent();
        }

        public static readonly StyledProperty<string> IconProperty =
            AvaloniaProperty.Register<TabRepository, string>(nameof(Icon));
        public string Icon
        {
            get => GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }

        public static readonly StyledProperty<string> ToolTipTextProperty =
            AvaloniaProperty.Register<TabRepository, string>(nameof(ToolTipText));
        public string ToolTipText
        {
            get => GetValue(ToolTipTextProperty);
            set => SetValue(ToolTipTextProperty, value);
        }

        public static readonly StyledProperty<IEnumerable> ItemsSourceProperty =
            AvaloniaProperty.Register<TabRepository, IEnumerable>(nameof(ItemsSource));
        public IEnumerable ItemsSource
        {
            get => GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        // The menu of the entries of the list. None, the default, gives them no menu.
        public static readonly StyledProperty<EntryMenuKind> EntryMenuProperty =
            AvaloniaProperty.Register<TabRepository, EntryMenuKind>(nameof(EntryMenu));
        public EntryMenuKind EntryMenu
        {
            get => GetValue(EntryMenuProperty);
            set => SetValue(EntryMenuProperty, value);
        }

        public static readonly StyledProperty<Control?> AddContentProperty =
            LogicalPanelContent.Register<TabRepository>(nameof(AddContent));
        public Control? AddContent
        {
            get => GetValue(AddContentProperty);
            set => SetValue(AddContentProperty, value);
        }

        public static readonly StyledProperty<Control?> EditingPanelProperty =
            LogicalPanelContent.Register<TabRepository>(nameof(EditingPanel));
        public Control? EditingPanel
        {
            get => GetValue(EditingPanelProperty);
            set => SetValue(EditingPanelProperty, value);
        }
    }
}
