// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Settings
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

        public IEnumerable<KeyValuePair<string, string>> Roles()
        {
            if (!string.IsNullOrEmpty(Widget)) yield return new("OutlineWidget", Widget);
            if (!string.IsNullOrEmpty(Input)) yield return new("OutlineInput", Input);
            if (!string.IsNullOrEmpty(Popup)) yield return new("OutlinePopup", Popup);
            if (!string.IsNullOrEmpty(Tooltip)) yield return new("OutlineTooltip", Tooltip);
            if (!string.IsNullOrEmpty(Panel)) yield return new("OutlinePanel", Panel);
            if (!string.IsNullOrEmpty(Separator)) yield return new("Separator", Separator);
        }
    }
}
