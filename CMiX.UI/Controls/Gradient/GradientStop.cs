// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Controls.Gradient
{
    // One color of a gradient: the position from 0 to 1 and the color as #AARRGGBB.
    public sealed class GradientStop
    {
        public GradientStop(float position, string color)
        {
            Position = position;
            Color = color;
        }

        public float Position { get; }

        public string Color { get; }

        public GradientStop AtPosition(float position) => new GradientStop(position, Color);

        public GradientStop WithColor(string color) => new GradientStop(Position, color);
    }
}
