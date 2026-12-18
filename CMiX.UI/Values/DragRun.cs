// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Input;
using CMiX.UI.Drag;

namespace CMiX.UI.Values
{
    // The running value of one drag: the value at the press and the sum of every move since.
    internal sealed class DragRun
    {
        private double _pressValue;
        private double _runningValue;

        // Keeps the value at the press and starts the running value of the drag from it.
        public void Begin(double value)
        {
            _pressValue = value;
            _runningValue = value;
        }

        // Gives the value at the press.
        public double Restore() => _pressValue;

        // Adds the move to the running value and keeps it between the minimum and the maximum. The running value keeps every move.
        public double Move(double move, double minimum, double maximum)
        {
            _runningValue = Math.Clamp(_runningValue + move, minimum, maximum);
            return _runningValue;
        }

        // Gives the running value snapped to the step, between the minimum and the maximum.
        public double Snap(double step, double minimum, double maximum) =>
            Math.Clamp(DragStepRules.Snap(_runningValue, step), minimum, maximum);

        // Moves along a track: the full length is the full range. Shift makes the move fine. Ctrl gives the value snapped to a tenth of the range.
        public double MoveAlong(double move, double length, double minimum, double maximum, KeyModifiers modifiers)
        {
            var range = maximum - minimum;
            var running = Move(move / length * range * DragStepRules.FineFactorOf(modifiers), minimum, maximum);

            if (!modifiers.HasFlag(KeyModifiers.Control))
                return running;

            return Snap(range / DragStepRules.SnapStepsPerRange, minimum, maximum);
        }
    }
}
