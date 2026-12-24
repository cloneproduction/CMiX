// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace CMiX.UI.Wheel;

// Ctrl and the wheel over a ToggleButton flip it once per wheel event. A plain wheel goes on to the panel around.
public static class ToggleButtonWheel
{
    public static readonly AttachedProperty<bool> IsSteppableProperty =
        AvaloniaProperty.RegisterAttached<ToggleButton, bool>("IsSteppable", typeof(ToggleButtonWheel), false);

    public static bool GetIsSteppable(ToggleButton toggle) => toggle.GetValue(IsSteppableProperty);
    public static void SetIsSteppable(ToggleButton toggle, bool value) => toggle.SetValue(IsSteppableProperty, value);

    static ToggleButtonWheel() => WheelStepSwitch.Follow<ToggleButton>(IsSteppableProperty, OnTunnel, RoutingStrategies.Tunnel);

    private static void OnTunnel(object? sender, PointerWheelEventArgs e)
    {
        var toggle = (ToggleButton)sender!;
        if (!WheelStepRules.IsStepFor(toggle, e))
            return;

        // SetCurrentValue keeps every binding of IsChecked, as a click of Avalonia does.
        toggle.SetCurrentValue(ToggleButton.IsCheckedProperty, toggle.IsChecked != true);
        RunCommandOf(toggle);
        e.Handled = true;
    }

    // A wheel step runs the command of the toggle, as a click does.
    private static void RunCommandOf(ToggleButton toggle)
    {
        var command = toggle.Command;
        if (command is null || !command.CanExecute(toggle.CommandParameter))
            return;

        command.Execute(toggle.CommandParameter);
    }
}
