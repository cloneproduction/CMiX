// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace CMiX.UI.Controls.Parts
{
    // Ctrl and the wheel over a closed ComboBox move its selection by one item per wheel event. A plain wheel goes on to the panel around.
    public static class ComboBoxWheel
    {
        public static readonly AttachedProperty<bool> IsSteppableProperty =
            AvaloniaProperty.RegisterAttached<ComboBox, bool>("IsSteppable", typeof(ComboBoxWheel), false);

        public static bool GetIsSteppable(ComboBox comboBox) => comboBox.GetValue(IsSteppableProperty);
        public static void SetIsSteppable(ComboBox comboBox, bool value) => comboBox.SetValue(IsSteppableProperty, value);

        // The wheel event that the tunnel handler marked as handled. Only that event gets its mark cleared.
        private static readonly AttachedProperty<PointerWheelEventArgs?> HeldWheelProperty =
            AvaloniaProperty.RegisterAttached<ComboBox, PointerWheelEventArgs?>("HeldWheel", typeof(ComboBoxWheel));

        static ComboBoxWheel()
        {
            IsSteppableProperty.Changed.AddClassHandler<ComboBox>((comboBox, e) =>
            {
                comboBox.RemoveHandler(InputElement.PointerWheelChangedEvent, OnTunnel);
                comboBox.RemoveHandler(InputElement.PointerWheelChangedEvent, OnBubble);

                if (e.NewValue is true)
                {
                    comboBox.AddHandler(InputElement.PointerWheelChangedEvent, OnTunnel, RoutingStrategies.Tunnel);
                    comboBox.AddHandler(InputElement.PointerWheelChangedEvent, OnBubble, RoutingStrategies.Bubble, handledEventsToo: true);
                }
            });
        }

        private static bool IsStep(PointerWheelEventArgs e) =>
            e.KeyModifiers.HasFlag(KeyModifiers.Control) && e.Delta.Y != 0;

        private static void OnTunnel(object? sender, PointerWheelEventArgs e)
        {
            var comboBox = (ComboBox)sender!;
            if (comboBox.IsDropDownOpen || e.Handled)
                return;

            // The mark stops the ComboBox of Avalonia, which selects on a plain wheel when it has the focus.
            e.Handled = true;
            if (!IsStep(e))
            {
                comboBox.SetValue(HeldWheelProperty, e);
                return;
            }

            if (comboBox.ItemCount == 0)
                return;

            var step = 1;
            if (e.Delta.Y > 0)
                step = -1;

            comboBox.SelectedIndex = Math.Clamp(comboBox.SelectedIndex + step, 0, comboBox.ItemCount - 1);
        }

        // The mark is cleared after the ComboBox, so the panel around scrolls.
        private static void OnBubble(object? sender, PointerWheelEventArgs e)
        {
            var comboBox = (ComboBox)sender!;
            if (comboBox.GetValue(HeldWheelProperty) != e)
                return;

            comboBox.ClearValue(HeldWheelProperty);
            e.Handled = false;
        }
    }
}
