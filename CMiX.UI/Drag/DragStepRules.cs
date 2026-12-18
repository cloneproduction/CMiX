// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Input;

namespace CMiX.UI.Drag
{
    // The rules of a drag: Shift makes it fine, Ctrl snaps the value to a step, the cursor stays inside the track.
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

        // The cursor goes back on the thumb. At the end of the track the thumb is on the far edge, and a cursor on
        // the edge itself is outside the track, so the next press would miss the track. The cursor stays a few
        // units inside the track.
        public const double CursorInset = 3;

        // Keeps the point the cursor inset inside the track. The point and the track are in the same coordinates.
        public static Point InsideTheTrack(Point point, Rect track) =>
            new(
                ClampInset(point.X, track.X + CursorInset, track.Right - 1 - CursorInset),
                ClampInset(point.Y, track.Y + CursorInset, track.Bottom - 1 - CursorInset));

        // A track shorter than twice the inset keeps its middle.
        private static double ClampInset(double value, double low, double high)
        {
            if (low > high)
                return (low + high) / 2;

            return Math.Clamp(value, low, high);
        }
    }
}
