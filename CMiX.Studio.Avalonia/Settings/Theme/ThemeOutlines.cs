// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Settings.Theme
{
    // The Outline part of theme.json. Each value is a color as Avalonia parses it, #RRGGBB or #AARRGGBB.
    public class ThemeOutlines
    {
        public string? Widget { get; set; }

        public string? Input { get; set; }

        public string? Popup { get; set; }

        public string? Tooltip { get; set; }

        public string? Panel { get; set; }

        public string? Separator { get; set; }

        public IEnumerable<KeyValuePair<string, string>> Roles() => ThemeRoles.Named(
            new("OutlineWidget", Widget),
            new("OutlineInput", Input),
            new("OutlinePopup", Popup),
            new("OutlineTooltip", Tooltip),
            new("OutlinePanel", Panel),
            new("Separator", Separator));
    }
}
