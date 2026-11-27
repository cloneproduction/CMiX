// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;

namespace CMiX.UI.Controls.Parts
{
    // Ctrl and the wheel over a RadioButton check the next or the previous RadioButton of its group. A plain wheel goes on to the panel around.
    public static class RadioButtonWheel
    {
        public static readonly AttachedProperty<bool> IsSteppableProperty =
            AvaloniaProperty.RegisterAttached<RadioButton, bool>("IsSteppable", typeof(RadioButtonWheel), false);

        public static bool GetIsSteppable(RadioButton radio) => radio.GetValue(IsSteppableProperty);
        public static void SetIsSteppable(RadioButton radio, bool value) => radio.SetValue(IsSteppableProperty, value);

        static RadioButtonWheel()
        {
            IsSteppableProperty.Changed.AddClassHandler<RadioButton>((radio, e) =>
            {
                radio.RemoveHandler(InputElement.PointerWheelChangedEvent, OnTunnel);

                if (e.NewValue is true)
                    radio.AddHandler(InputElement.PointerWheelChangedEvent, OnTunnel, RoutingStrategies.Tunnel);
            });
        }

        private static void OnTunnel(object? sender, PointerWheelEventArgs e)
        {
            var radio = (RadioButton)sender!;
            if (e.Handled || !WheelStepRules.IsStep(e) || !radio.IsEffectivelyEnabled)
                return;

            var group = GroupOf(radio);
            var index = group.FindIndex(button => button.IsChecked == true);
            var next = WheelStepRules.Next(index, group.Count, e.Delta.Y);

            group[next].SetCurrentValue(ToggleButton.IsCheckedProperty, true);
            e.Handled = true;
        }

        // The RadioButtons of the same parent with the same GroupName, in the order of the parent.
        private static List<RadioButton> GroupOf(RadioButton radio)
        {
            var groupName = radio.GroupName ?? string.Empty;
            if (radio.Parent is not ILogical parent)
                return new List<RadioButton> { radio };

            return parent.GetLogicalChildren()
                .OfType<RadioButton>()
                .Where(button => (button.GroupName ?? string.Empty) == groupName)
                .ToList();
        }
    }
}
