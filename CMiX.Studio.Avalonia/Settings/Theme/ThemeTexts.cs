// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Settings.Theme
{
    // The Text part of theme.json. Each value is a color as Avalonia parses it, #RRGGBB or #AARRGGBB.
    public class ThemeTexts
    {
        public string? Normal { get; set; }

        public string? Quiet { get; set; }

        public string? Muted { get; set; }

        public string? On { get; set; }

        public IEnumerable<KeyValuePair<string, string>> Roles() => ThemeRoles.Named(
            new("Text", Normal),
            new("TextQuiet", Quiet),
            new("TextMuted", Muted),
            new("TextOn", On));
    }
}
