// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Settings.Theme
{
    // The Surface part of theme.json. Each value is a color as Avalonia parses it, #RRGGBB or #AARRGGBB.
    public class ThemeSurfaces
    {
        public string? Window { get; set; }

        public string? Side { get; set; }

        public string? Panel { get; set; }

        public string? Card { get; set; }

        public string? Toolbar { get; set; }

        public string? Raised { get; set; }

        public string? Input { get; set; }

        public string? Popup { get; set; }

        public string? SubBand { get; set; }

        public string? On { get; set; }

        public string? Open { get; set; }

        public string? Selected { get; set; }

        public IEnumerable<KeyValuePair<string, string>> Roles() => ThemeRoles.Named(
            new("SurfaceWindow", Window),
            new("SurfaceSide", Side),
            new("SurfacePanel", Panel),
            new("SurfaceCard", Card),
            new("SurfaceToolbar", Toolbar),
            new("SurfaceRaised", Raised),
            new("SurfaceInput", Input),
            new("SurfacePopup", Popup),
            new("SurfaceSubBand", SubBand),
            new("SurfaceOn", On),
            new("SurfaceOpen", Open),
            new("SurfaceSelected", Selected));
    }
}
