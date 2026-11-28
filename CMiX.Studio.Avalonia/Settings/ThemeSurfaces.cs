// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Settings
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

        public IEnumerable<KeyValuePair<string, string>> Roles()
        {
            if (!string.IsNullOrEmpty(Window)) yield return new("SurfaceWindow", Window);
            if (!string.IsNullOrEmpty(Side)) yield return new("SurfaceSide", Side);
            if (!string.IsNullOrEmpty(Panel)) yield return new("SurfacePanel", Panel);
            if (!string.IsNullOrEmpty(Card)) yield return new("SurfaceCard", Card);
            if (!string.IsNullOrEmpty(Toolbar)) yield return new("SurfaceToolbar", Toolbar);
            if (!string.IsNullOrEmpty(Raised)) yield return new("SurfaceRaised", Raised);
            if (!string.IsNullOrEmpty(Input)) yield return new("SurfaceInput", Input);
            if (!string.IsNullOrEmpty(Popup)) yield return new("SurfacePopup", Popup);
            if (!string.IsNullOrEmpty(SubBand)) yield return new("SurfaceSubBand", SubBand);
            if (!string.IsNullOrEmpty(On)) yield return new("SurfaceOn", On);
            if (!string.IsNullOrEmpty(Open)) yield return new("SurfaceOpen", Open);
            if (!string.IsNullOrEmpty(Selected)) yield return new("SurfaceSelected", Selected);
        }
    }
}
