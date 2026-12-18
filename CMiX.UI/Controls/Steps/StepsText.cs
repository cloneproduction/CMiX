// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CMiX.UI.Controls.Steps
{
    // The values of the steps as text, for Copy and Paste: the ValueCount values from 0 to 1, semicolon separated.
    internal static class StepsText
    {
        private const char ValueSeparator = ';';

        public static string Format(StepsEdit steps) =>
            string.Join(ValueSeparator, steps.Values.Select(value => value.ToString("R", CultureInfo.InvariantCulture)));

        // The text holds exactly ValueCount values, and each value is from 0 to 1.
        public static bool TryParse(string? text, out IReadOnlyList<float> values)
        {
            var parsed = new List<float>();
            values = parsed;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            var parts = text.Split(ValueSeparator);
            if (parts.Length != StepsEdit.ValueCount)
                return false;

            foreach (var part in parts)
            {
                if (!float.TryParse(part.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                    return false;
                if (float.IsNaN(value) || value < 0f || value > 1f)
                    return false;
                parsed.Add(value);
            }

            return true;
        }
    }
}
