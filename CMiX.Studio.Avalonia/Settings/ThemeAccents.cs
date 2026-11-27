// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Settings
{
    // The Accent part of theme.json. Each value is a color as Avalonia parses it, #RRGGBB or #AARRGGBB.
    public class ThemeAccents
    {
        public string? On { get; set; }

        public string? Muted { get; set; }

        public IEnumerable<KeyValuePair<string, string>> Roles()
        {
            if (!string.IsNullOrEmpty(On)) yield return new("Accent", On);
            if (!string.IsNullOrEmpty(Muted)) yield return new("AccentMuted", Muted);
        }
    }
}
