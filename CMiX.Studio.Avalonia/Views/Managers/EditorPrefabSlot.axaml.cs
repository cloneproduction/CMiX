// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CMiX.UI.Controls.Parts;

namespace CMiX.Studio.Avalonia.Views.Managers
{
    // The slot list of a manager and the editor of its selected item. The DataContext is the manager.
    public partial class EditorPrefabSlot : UserControl
    {
        public EditorPrefabSlot()
        {
            InitializeComponent();
        }

        public static readonly StyledProperty<IEnumerable> ItemsSourceProperty =
            AvaloniaProperty.Register<EditorPrefabSlot, IEnumerable>(nameof(ItemsSource));
        public IEnumerable ItemsSource
        {
            get => GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public static readonly StyledProperty<IBrush?> ItemIconBrushProperty =
            AvaloniaProperty.Register<EditorPrefabSlot, IBrush?>(nameof(ItemIconBrush));

        // The colour of the icon of each row, for the ListBoxCMiX. Null keeps the grey icon.
        public IBrush? ItemIconBrush
        {
            get => GetValue(ItemIconBrushProperty);
            set => SetValue(ItemIconBrushProperty, value);
        }

        public static readonly StyledProperty<Control?> AddContentProperty =
            LogicalPanelContent.Register<EditorPrefabSlot>(nameof(AddContent));
        public Control? AddContent
        {
            get => GetValue(AddContentProperty);
            set => SetValue(AddContentProperty, value);
        }

        public static readonly StyledProperty<Control?> EditingPanelProperty =
            LogicalPanelContent.Register<EditorPrefabSlot>(nameof(EditingPanel));
        public Control? EditingPanel
        {
            get => GetValue(EditingPanelProperty);
            set => SetValue(EditingPanelProperty, value);
        }
    }
}
