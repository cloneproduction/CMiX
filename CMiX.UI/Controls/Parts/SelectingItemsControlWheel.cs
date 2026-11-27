// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace CMiX.UI.Controls.Parts
{
    // Ctrl and the wheel over an item of a ListBox or a TabControl move its selection by one item per wheel event.
    public static class SelectingItemsControlWheel
    {
        public static readonly AttachedProperty<bool> IsSteppableProperty =
            AvaloniaProperty.RegisterAttached<SelectingItemsControl, bool>("IsSteppable", typeof(SelectingItemsControlWheel), false);

        public static bool GetIsSteppable(SelectingItemsControl control) => control.GetValue(IsSteppableProperty);
        public static void SetIsSteppable(SelectingItemsControl control, bool value) => control.SetValue(IsSteppableProperty, value);

        static SelectingItemsControlWheel()
        {
            IsSteppableProperty.Changed.AddClassHandler<SelectingItemsControl>((control, e) =>
            {
                control.RemoveHandler(InputElement.PointerWheelChangedEvent, OnBubble);

                if (e.NewValue is true)
                    control.AddHandler(InputElement.PointerWheelChangedEvent, OnBubble, RoutingStrategies.Bubble);
            });
        }

        // Moves the selection by one item and marks the event as handled.
        public static void Step(SelectingItemsControl control, PointerWheelEventArgs e)
        {
            e.Handled = true;
            if (control.ItemCount > 0)
                control.SelectedIndex = WheelStepRules.Next(control.SelectedIndex, control.ItemCount, e.Delta.Y);
        }

        // The bubble comes after the controls inside an item, so a control that takes the wheel wins.
        private static void OnBubble(object? sender, PointerWheelEventArgs e)
        {
            var control = (SelectingItemsControl)sender!;
            if (e.Handled || !WheelStepRules.IsStep(e) || !control.IsEffectivelyEnabled)
                return;

            if (!IsOverContainer(control, e.Source as Visual))
                return;

            Step(control, e);
        }

        // True when the source is in an item container of this control. The content of a tab is not in a container.
        private static bool IsOverContainer(SelectingItemsControl control, Visual? source)
        {
            for (var visual = source; visual != null && visual != control; visual = visual.GetVisualParent())
            {
                if (visual is Control candidate && control.IndexFromContainer(candidate) >= 0)
                    return true;
            }

            return false;
        }
    }
}
