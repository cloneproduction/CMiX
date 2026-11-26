// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Input;

namespace CMiX.UI.Controls.Parts
{
    // Ctrl and the wheel move a selection by one item per wheel event. A plain wheel never changes a selection.
    public static class WheelStepRules
    {
        public static bool IsStep(PointerWheelEventArgs e) =>
            e.KeyModifiers.HasFlag(KeyModifiers.Control) && e.Delta.Y != 0;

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
