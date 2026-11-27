// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace CMiX.UI.Controls.Parts
{
    // Ctrl and the wheel over a ToggleButton flip it once per wheel event. A plain wheel goes on to the panel around.
    public static class ToggleButtonWheel
    {
        public static readonly AttachedProperty<bool> IsSteppableProperty =
            AvaloniaProperty.RegisterAttached<ToggleButton, bool>("IsSteppable", typeof(ToggleButtonWheel), false);

        public static bool GetIsSteppable(ToggleButton toggle) => toggle.GetValue(IsSteppableProperty);
        public static void SetIsSteppable(ToggleButton toggle, bool value) => toggle.SetValue(IsSteppableProperty, value);

        static ToggleButtonWheel()
        {
            IsSteppableProperty.Changed.AddClassHandler<ToggleButton>((toggle, e) =>
            {
                toggle.RemoveHandler(InputElement.PointerWheelChangedEvent, OnTunnel);

                if (e.NewValue is true)
                    toggle.AddHandler(InputElement.PointerWheelChangedEvent, OnTunnel, RoutingStrategies.Tunnel);
            });
        }

        private static void OnTunnel(object? sender, PointerWheelEventArgs e)
        {
            var toggle = (ToggleButton)sender!;
            if (e.Handled || !WheelStepRules.IsStep(e) || !toggle.IsEnabled)
                return;

            // SetCurrentValue keeps every binding of IsChecked, as a click of Avalonia does.
            toggle.SetCurrentValue(ToggleButton.IsCheckedProperty, toggle.IsChecked != true);
            e.Handled = true;
        }
    }
}
