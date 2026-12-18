// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Input;
using CMiX.UI.Drag;

namespace CMiX.UI.Wheel
{
    // Ctrl and the wheel move a selection or a value by one step per wheel event. A plain wheel never changes them.
    public static class WheelStepRules
    {
        // Ctrl and the wheel step a slider by this part of its range.
        public const double WheelStepsPerRange = 100;

        public static bool IsStep(PointerWheelEventArgs e) =>
            e.KeyModifiers.HasFlag(KeyModifiers.Control) && e.Delta.Y != 0;

        // Ctrl and the wheel over an enabled control that no inner control has taken.
        public static bool IsStepFor(InputElement control, PointerWheelEventArgs e) =>
            !e.Handled && IsStep(e) && control.IsEffectivelyEnabled;

        // The wheel up adds the step and the wheel down subtracts it, whatever the size of the delta. Shift gives a tenth of it.
        public static double SignedStep(PointerWheelEventArgs e, double step)
        {
            if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
                step *= DragStepRules.FineFactor;

            return Math.Sign(e.Delta.Y) * step;
        }

        // The wheel up gives +1 and the wheel down -1, also with Shift.
        public static double SignedWholeStep(PointerWheelEventArgs e) => Math.Sign(e.Delta.Y);

        // The wheel up selects the item before, the wheel down the item after. The index stops at the first and the last item.
        public static int Next(int index, int count, double deltaY)
        {
            if (count <= 0)
                return -1;

            var step = 1;
            if (deltaY > 0)
                step = -1;

            if (index < 0)
                return 0;

            return Math.Clamp(index + step, 0, count - 1);
        }
    }
}
