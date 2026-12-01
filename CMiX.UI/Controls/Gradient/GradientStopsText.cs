// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia.Media;

namespace CMiX.UI.Controls.Gradient
{
    // The stops of a gradient as text, for Copy and Paste: one #AARRGGBB@position per stop, comma separated.
    public static class GradientStopsText
    {
        private const char StopSeparator = ',';
        private const char PositionSeparator = '@';
        private const int MinimumCount = 2;

        public static string Format(GradientStops stops) =>
            string.Join(StopSeparator, stops.Stops.Select(stop =>
                stop.Color + PositionSeparator + stop.Position.ToString("R", CultureInfo.InvariantCulture)));

        // A color is #AARRGGBB, #RRGGBB or the name of a color. A position is from 0 to 1. The last stop is active.
        public static bool TryParse(string? text, out GradientStops stops)
        {
            stops = GradientStops.Default();
            if (string.IsNullOrWhiteSpace(text))
                return false;

            var parsed = new List<GradientStop>();
            foreach (var part in text.Split(StopSeparator))
            {
                if (!TryParseStop(part, out var stop))
                    return false;
                parsed.Add(stop);
            }

            if (parsed.Count < MinimumCount)
                return false;

            var sorted = parsed.OrderBy(stop => stop.Position).ToList();
            Build(stops, sorted);
            return true;
        }

        private static bool TryParseStop(string part, out GradientStop stop)
        {
            stop = new GradientStop(0f, string.Empty);
            var pieces = part.Trim().Split(PositionSeparator);
            if (pieces.Length != 2)
                return false;

            if (!Color.TryParse(pieces[0].Trim(), out var color))
                return false;

            if (!float.TryParse(pieces[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var position))
                return false;

            if (position < 0f || position > 1f)
                return false;

            stop = new GradientStop(position, "#" + color.ToUInt32().ToString("X8", CultureInfo.InvariantCulture));
            return true;
        }

        // The default stops take the first and the last position, the other stops are added, then every stop takes its color.
        private static void Build(GradientStops stops, List<GradientStop> sorted)
        {
            stops.Move(1, sorted[sorted.Count - 1].Position);
            stops.Move(0, sorted[0].Position);
            for (var i = 1; i < sorted.Count - 1; i++)
                stops.Add(sorted[i].Position);

            for (var i = 0; i < sorted.Count; i++)
            {
                stops.Select(i);
                stops.SetColor(sorted[i].Color);
            }
        }
    }
}
