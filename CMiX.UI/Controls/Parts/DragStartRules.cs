// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;

namespace CMiX.UI.Controls.Parts
{
    // A press becomes a drag when the pointer moves Distance pixels or more. A shorter move is a click.
    public static class DragStartRules
    {
        public const double Distance = 4.0;

        public static bool IsDrag(Point start, Point now)
        {
            double dx = now.X - start.X;
            double dy = now.Y - start.Y;
            return Math.Sqrt(dx * dx + dy * dy) >= Distance;
        }
    }
}
