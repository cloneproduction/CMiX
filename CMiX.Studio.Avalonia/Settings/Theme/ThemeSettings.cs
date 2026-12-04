// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CMiX.Studio.Avalonia.Settings.Theme
{
    // The colors of the roles of the theme. The Studio reads this file from theme.json, next to studio-settings.json.
    // A key that the file does not name keeps the value of the theme. Example file content:
    //
    // {
    //   "Surface": { "Window": "#161616", "Side": "#1E1E1E", "Panel": "#1E1E1E", "Card": "#282828", "Toolbar": "#282828", "Raised": "#303030", "Input": "#1D1D1D", "Popup": "#181818", "SubBand": "#18000000", "On": "#555555", "Open": "#555555", "Selected": "#1FFFFFFF" },
    //   "Outline": { "Widget": "#3D3D3D", "Input": "#353535", "Popup": "#3A3A3A", "Tooltip": "#242424", "Panel": "#11FFFFFF", "Separator": "#414141" },
    //   "Text": { "Normal": "#E6E6E6", "Quiet": "#CCCCCC", "Muted": "#989898", "On": "#FFFFFF" },
    //   "Accent": { "On": "#5680C2", "Muted": "#4D6490" },
    //   "Slider": { "Fill": "#555555" }
    // }
    public class ThemeSettings
    {
        public const string FileName = "theme.json";

        public static string DefaultPath => Path.Combine(AppContext.BaseDirectory, FileName);

        public ThemeSurfaces Surface { get; set; } = new();

        public ThemeOutlines Outline { get; set; } = new();

        public ThemeTexts Text { get; set; } = new();

        public ThemeAccents Accent { get; set; } = new();

        public ThemeSlider Slider { get; set; } = new();

        // The keys that this build does not know. A save writes them back.
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? ExtensionData { get; set; }

        // The role key and the color of every value that the file names. A section that the file sets to null gives no role.
        public IEnumerable<KeyValuePair<string, string>> Roles() =>
            (Surface ?? new()).Roles()
                .Concat((Outline ?? new()).Roles())
                .Concat((Text ?? new()).Roles())
                .Concat((Accent ?? new()).Roles())
                .Concat((Slider ?? new()).Roles());
    }
}
