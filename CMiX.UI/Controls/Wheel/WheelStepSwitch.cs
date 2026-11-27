// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace CMiX.UI.Controls.Wheel
{
    // Switches the wheel handler of a Ctrl and wheel step on and off with its IsSteppable property.
    public static class WheelStepSwitch
    {
        // Adds the wheel handler to a control while its IsSteppable is true, and removes it when it turns false.
        public static void Follow<TControl>(AttachedProperty<bool> isSteppable, EventHandler<PointerWheelEventArgs> handler, RoutingStrategies routes)
            where TControl : Control
        {
            isSteppable.Changed.AddClassHandler<TControl>((control, e) =>
            {
                control.RemoveHandler(InputElement.PointerWheelChangedEvent, handler);

                if (e.NewValue is true)
                    control.AddHandler(InputElement.PointerWheelChangedEvent, handler, routes);
            });
        }
    }
}
