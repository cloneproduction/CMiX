// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Settings.Theme
{
    // The theme file of the Studio at one path. A test gives a temp path.
    public sealed class ThemeSettingsFile
    {
        public ThemeSettingsFile(string filePath) => FilePath = filePath;

        public string FilePath { get; }

        // A missing, empty, broken or locked file gives an empty ThemeSettings. The Studio must start in every case.
        public ThemeSettings Load() => JsonSettingsFile.Load<ThemeSettings>(FilePath);
    }
}
