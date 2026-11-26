// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace CMiX.UI.Controls.Parts
{
    // Ctrl and the wheel over a control that is not a ComboBox move its SelectedItem by one item of its ItemsSource. A plain wheel goes on to the panel around.
    public static class SelectionWheel
    {
        public static readonly AttachedProperty<IEnumerable?> ItemsSourceProperty =
            AvaloniaProperty.RegisterAttached<Control, IEnumerable?>("ItemsSource", typeof(SelectionWheel));

        public static readonly AttachedProperty<object?> SelectedItemProperty =
            AvaloniaProperty.RegisterAttached<Control, object?>("SelectedItem", typeof(SelectionWheel), defaultBindingMode: BindingMode.TwoWay);

        public static IEnumerable? GetItemsSource(Control control) => control.GetValue(ItemsSourceProperty);
        public static void SetItemsSource(Control control, IEnumerable? value) => control.SetValue(ItemsSourceProperty, value);

        public static object? GetSelectedItem(Control control) => control.GetValue(SelectedItemProperty);
        public static void SetSelectedItem(Control control, object? value) => control.SetValue(SelectedItemProperty, value);

        static SelectionWheel()
        {
            ItemsSourceProperty.Changed.AddClassHandler<Control>((control, e) =>
            {
                control.RemoveHandler(InputElement.PointerWheelChangedEvent, OnTunnel);

                if (e.NewValue != null)
                    control.AddHandler(InputElement.PointerWheelChangedEvent, OnTunnel, RoutingStrategies.Tunnel);
            });
        }

        private static void OnTunnel(object? sender, PointerWheelEventArgs e)
        {
            if (e.Handled || !WheelStepRules.IsStep(e))
                return;

            var control = (Control)sender!;
            var items = ItemsOf(control);
            e.Handled = true;
            if (items.Count == 0)
                return;

            var index = items.IndexOf(GetSelectedItem(control));
            SetSelectedItem(control, items[WheelStepRules.Next(index, items.Count, e.Delta.Y)]);
        }

        private static IList ItemsOf(Control control)
        {
            var source = GetItemsSource(control);
            if (source == null)
                return Array.Empty<object?>();

            if (source is IList list)
                return list;

            return source.Cast<object?>().ToList();
        }
    }
}
