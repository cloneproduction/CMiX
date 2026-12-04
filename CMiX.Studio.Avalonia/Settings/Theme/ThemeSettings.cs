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
    // A key that the file does not name keeps the value of the theme. docs/DEVELOPMENT.md shows the file.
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
