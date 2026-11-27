// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;

namespace CMiX.UI.Controls.Parts
{
    // A value with a slot at each end: a cell of ControlHeightMD that touches the field, no cell for an empty slot, and the corners of the stack position.
    public class ContentControlSlots : ContentControl
    {
        public static readonly StyledProperty<object?> LeadingContentProperty =
            AvaloniaProperty.Register<ContentControlSlots, object?>(nameof(LeadingContent));

        public static readonly StyledProperty<object?> TrailingContentProperty =
            AvaloniaProperty.Register<ContentControlSlots, object?>(nameof(TrailingContent));

        // A slot control is a logical child, so the presenter that shows it leaves its template parent alone.
        static ContentControlSlots()
        {
            LeadingContentProperty.Changed.AddClassHandler<ContentControlSlots>((slots, e) => slots.ReplaceLogicalChild(e));
            TrailingContentProperty.Changed.AddClassHandler<ContentControlSlots>((slots, e) => slots.ReplaceLogicalChild(e));
        }

        public object? LeadingContent
        {
            get => GetValue(LeadingContentProperty);
            set => SetValue(LeadingContentProperty, value);
        }

        public object? TrailingContent
        {
            get => GetValue(TrailingContentProperty);
            set => SetValue(TrailingContentProperty, value);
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
