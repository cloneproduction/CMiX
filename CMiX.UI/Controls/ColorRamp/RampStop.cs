// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Controls.ColorRamp
{
    // One color of a gradient: the position from 0 to 1 and the color as #AARRGGBB.
    public sealed class RampStop
    {
        public RampStop(float position, string color)
        {
            Position = position;
            Color = color;
        }

        public float Position { get; }

        public string Color { get; }

        public RampStop AtPosition(float position) => new RampStop(position, Color);

        public RampStop WithColor(string color) => new RampStop(Position, color);
    }
}
