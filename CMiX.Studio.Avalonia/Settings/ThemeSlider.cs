// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Settings
{
    // The Slider part of theme.json. The value is a color as Avalonia parses it, #RRGGBB or #AARRGGBB.
    public class ThemeSlider
    {
        public string? Fill { get; set; }

        public IEnumerable<KeyValuePair<string, string>> Roles()
        {
            if (!string.IsNullOrEmpty(Fill)) yield return new("SliderFill", Fill);
        }
    }
}
