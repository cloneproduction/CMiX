// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia.Media;
using CMiX.UI.Controls.Number;

namespace CMiX.UI.Controls.ColorRamp
{
    // The stops of a gradient as text, for Copy and Paste: one #AARRGGBB@position per stop, comma separated.
    public static class RampText
    {
        private const char StopSeparator = ',';
        private const char PositionSeparator = '@';
        private const int MinimumCount = 2;

        public static string Format(Ramp stops) =>
            string.Join(StopSeparator, stops.Stops.Select(stop =>
                stop.Color + PositionSeparator + stop.Position.ToString("R", CultureInfo.InvariantCulture)));

        // A color is #AARRGGBB, #RRGGBB or the name of a color. A position is from 0 to 1. The stops come in the order of the position.
        public static bool TryParse(string? text, out IReadOnlyList<RampStop> stops)
        {
            var parsed = new List<RampStop>();
            stops = parsed;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            foreach (var part in text.Split(StopSeparator))
            {
                if (!TryParseStop(part, out var stop))
                    return false;
                parsed.Add(stop);
            }

            if (parsed.Count < MinimumCount)
                return false;

            parsed.Sort((a, b) => a.Position.CompareTo(b.Position));
            return true;
        }

        private static bool TryParseStop(string part, out RampStop stop)
        {
            stop = new RampStop(0f, string.Empty);
            var pieces = part.Trim().Split(PositionSeparator);
            if (pieces.Length != 2)
                return false;

            if (!Color.TryParse(pieces[0].Trim(), out var color))
                return false;

            if (!float.TryParse(pieces[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var position))
                return false;

            if (position < 0f || position > 1f)
                return false;

            stop = new RampStop(position, ValueText.Format(color));
            return true;
        }
    }
}
