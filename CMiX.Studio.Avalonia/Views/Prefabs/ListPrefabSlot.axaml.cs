// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CMiX.Studio.Avalonia.Views.Menus;

namespace CMiX.Studio.Avalonia.Views.Prefabs
{
    public partial class ListPrefabSlot : ListPrefab
    {
        public ListPrefabSlot()
        {
            InitializeComponent();
            prefabListBox.ContainerPrepared += (_, e) => ContextMenuPrefab.AttachTo(e.Container, EntryMenu);
        }

        // The menu of the entries. None, the default, gives them no menu.
        public static readonly StyledProperty<EntryMenuKind> EntryMenuProperty =
            AvaloniaProperty.Register<ListPrefabSlot, EntryMenuKind>(nameof(EntryMenu));
        public EntryMenuKind EntryMenu
        {
            get => GetValue(EntryMenuProperty);
            set => SetValue(EntryMenuProperty, value);
        }

        // The least number of entries of the list. Zero, the default, takes the token ListVisibleItems when the
        // manager is in a window.
        public static readonly StyledProperty<int> MinItemCountProperty =
            AvaloniaProperty.Register<ListPrefabSlot, int>(nameof(MinItemCount));
        public int MinItemCount
        {
            get => GetValue(MinItemCountProperty);
            set => SetValue(MinItemCountProperty, value);
        }

        public static readonly StyledProperty<IBrush?> ItemIconBrushProperty =
            AvaloniaProperty.Register<ListPrefabSlot, IBrush?>(nameof(ItemIconBrush));

        // The colour of the icon of each entry, for the ListBoxCMiX. Null keeps the grey icon.
        public IBrush? ItemIconBrush
        {
            get => GetValue(ItemIconBrushProperty);
            set => SetValue(ItemIconBrushProperty, value);
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);

            if (MinItemCount == 0 && this.TryFindResource("ListVisibleItems", ActualThemeVariant, out var entries) && entries is int count)
                SetCurrentValue(MinItemCountProperty, count);
        }
    }
}
