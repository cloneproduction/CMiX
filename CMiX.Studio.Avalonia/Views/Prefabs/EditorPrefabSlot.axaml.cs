// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CMiX.UI.VisualTree;

namespace CMiX.Studio.Avalonia.Views.Prefabs
{
    // The slot list of a manager and the editor of its selected item. The DataContext is the manager.
    public partial class EditorPrefabSlot : ListPrefab
    {
        public EditorPrefabSlot()
        {
            InitializeComponent();
        }

        public static readonly StyledProperty<IBrush?> ItemIconBrushProperty =
            AvaloniaProperty.Register<EditorPrefabSlot, IBrush?>(nameof(ItemIconBrush));

        // The colour of the icon of each entry, for the ListBoxCMiX. Null keeps the grey icon.
        public IBrush? ItemIconBrush
        {
            get => GetValue(ItemIconBrushProperty);
            set => SetValue(ItemIconBrushProperty, value);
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
