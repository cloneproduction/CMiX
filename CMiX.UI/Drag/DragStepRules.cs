// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Input;

namespace CMiX.UI.Drag
{
    // The keys of a drag: Shift makes it fine, Ctrl snaps the value to a step.
    public static class DragStepRules
    {
        // Shift multiplies a move by this factor. The Ctrl step of the wheel uses it too.
        public const double FineFactor = 0.1;

        // Ctrl snaps the value of a decimal DragValue to this step.
        public const double SnapStepDecimal = 1;

        // Ctrl snaps the value of an integer DragValue to this step.
        public const double SnapStepInteger = 10;

        // Ctrl snaps the value of a slider to this part of its range.
        public const double SnapStepsPerRange = 10;

        public static double FineFactorOf(KeyModifiers modifiers)
        {
            if (modifiers.HasFlag(KeyModifiers.Shift))
                return FineFactor;

            return 1;
        }

        // Rounds the value to the nearest multiple of the step. A value halfway goes to the even multiple (Math.Round).
        public static double Snap(double value, double step) => Math.Round(value / step) * step;
    }
}
