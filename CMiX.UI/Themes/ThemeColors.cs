// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Media;

namespace CMiX.UI.Themes
{
    // Writes the Color and the SolidColorBrush of each role from a theme file, then derives the hover and pressed keys.
    public static class ThemeColors
    {
        // A value that is not a color is skipped. The result holds the keys of the skipped values, so the caller can report them.
        public static IReadOnlyList<string> Apply(IResourceDictionary resources, IEnumerable<KeyValuePair<string, string>> roles)
        {
            var skipped = new List<string>();
            foreach (var role in roles)
            {
                if (!Color.TryParse(role.Value, out var color))
                {
                    skipped.Add(role.Key);
                    continue;
                }

                resources[role.Key] = color;
                resources[role.Key + "Brush"] = new SolidColorBrush(color);
            }

            ThemeBrushes.Derive(resources);
            return skipped;
        }
    }
}
