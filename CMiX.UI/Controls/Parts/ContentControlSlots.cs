// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;

namespace CMiX.UI.Controls.Parts
{
    // A value with a slot at each end: a cell of ControlHeightMD that touches the field, no cell for an empty slot. The content draws its own corners.
    public class ContentControlSlots : ContentControl
    {
        public static readonly StyledProperty<object?> LeadingContentProperty =
            AvaloniaProperty.Register<ContentControlSlots, object?>(nameof(LeadingContent));

        public object? LeadingContent
        {
            get => GetValue(LeadingContentProperty);
            set => SetValue(LeadingContentProperty, value);
        }

        public static readonly StyledProperty<object?> TrailingContentProperty =
            AvaloniaProperty.Register<ContentControlSlots, object?>(nameof(TrailingContent));

        public object? TrailingContent
        {
            get => GetValue(TrailingContentProperty);
            set => SetValue(TrailingContentProperty, value);
        }

        // Set on a panel: each ContentControlSlots below it keeps its trailing cell, also when the cell is empty.
        public static readonly AttachedProperty<bool> ReservesTrailingProperty =
            AvaloniaProperty.RegisterAttached<ContentControlSlots, Control, bool>("ReservesTrailing", inherits: true);

        public static bool GetReservesTrailing(Control control) => control.GetValue(ReservesTrailingProperty);

        public static void SetReservesTrailing(Control control, bool value) => control.SetValue(ReservesTrailingProperty, value);

        // A slot control is a logical child, so the presenter that shows it leaves its template parent alone.
        static ContentControlSlots()
        {
            LeadingContentProperty.Changed.AddClassHandler<ContentControlSlots>((slots, e) => slots.ReplaceLogicalChild(e));
            TrailingContentProperty.Changed.AddClassHandler<ContentControlSlots>((slots, e) => slots.ReplaceLogicalChild(e));
        }

        private void ReplaceLogicalChild(AvaloniaPropertyChangedEventArgs e)
        {
            if (e.OldValue is ILogical old)
                LogicalChildren.Remove(old);

            if (e.NewValue is ILogical child)
                LogicalChildren.Add(child);
        }
    }
}
