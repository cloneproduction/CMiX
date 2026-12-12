// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;

namespace CMiX.UI.Drag
{
    // The keys change the speed of a drag: Shift makes it fine, Ctrl makes it coarse.
    public static class DragStepRules
    {
        // Shift multiplies a move by this factor. The Ctrl step of the wheel uses it too.
        public const double FineFactor = 0.1;

        // Ctrl multiplies a move by this factor.
        public const double CoarseFactor = 10;

        // Shift wins when the user holds Shift and Ctrl.
        public static double FactorOf(KeyModifiers modifiers)
        {
            if (modifiers.HasFlag(KeyModifiers.Shift))
                return FineFactor;

            if (modifiers.HasFlag(KeyModifiers.Control))
                return CoarseFactor;

            return 1;
        }
    }
}
