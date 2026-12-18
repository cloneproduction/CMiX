// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.UI.Drag;
using CMiX.UI.Entries;
using CMiX.UI.KeyHints;

namespace CMiX.Studio.Avalonia.Views.Compositing
{
    public partial class EntryComposable : UserControl
    {
        public EntryComposable()
        {
            InitializeComponent();
            ContextMenuPrefab.AttachTo(this, EntryMenuKind.Composable, () => content.NameBox);
        }

        public static readonly StyledProperty<bool> DragHandleIsPressedProperty =
            AvaloniaProperty.Register<EntryComposable, bool>(nameof(DragHandleIsPressed), false, defaultBindingMode: BindingMode.TwoWay);
        public bool DragHandleIsPressed
        {
            get => GetValue(DragHandleIsPressedProperty);
            set => SetValue(DragHandleIsPressedProperty, value);
        }

        public static readonly StyledProperty<string?> IconKeyProperty =
            AvaloniaProperty.Register<EntryComposable, string?>(nameof(IconKey));
        public string? IconKey
        {
            get => GetValue(IconKeyProperty);
            set => SetValue(IconKeyProperty, value);
        }

        public static readonly StyledProperty<IBrush?> IconBrushProperty =
            AvaloniaProperty.Register<EntryComposable, IBrush?>(nameof(IconBrush));
        public IBrush? IconBrush
        {
            get => GetValue(IconBrushProperty);
            set => SetValue(IconBrushProperty, value);
        }

        // The entry shows the hints of the move only in a list that can move it. The list can change, so the entry reads it when the pointer enters.
        protected override void OnPointerEntered(PointerEventArgs e)
        {
            base.OnPointerEntered(e);
            KeyHintSource.SetHints(content, ListBoxReorder.IdleHintsOf(this));
        }

        // A press on the name or the empty area starts the drag. A press on a toggle or the icon does not.
        private void Content_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                DragHandleIsPressed = EntryPressRules.DragMoves(content.PartOf(e.Source));
        }

        private void Content_PointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (e.InitialPressMouseButton == MouseButton.Left)
                DragHandleIsPressed = false;
        }
    }
}
