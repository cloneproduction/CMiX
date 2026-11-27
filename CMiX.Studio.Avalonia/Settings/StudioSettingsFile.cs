// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;

namespace CMiX.Studio.Avalonia.Settings
{
    // The settings file of the Studio at one path. A test gives a temp path.
    public sealed class StudioSettingsFile
    {
        public StudioSettingsFile(string filePath) => FilePath = filePath;

        public string FilePath { get; }

        private StudioSettings? current;

        private string? lastText;

        // The last settings read or saved. The first call reads the disk.
        public StudioSettings Current => current ??= Load();

        // A missing, empty, broken or locked file falls back to defaults. The Studio must start in every case.
        public StudioSettings Load()
        {
            current = JsonSettingsFile.Load<StudioSettings>(FilePath);
            lastText = JsonSettingsFile.Serialize(current);
            return current;
        }

        public void Save(StudioSettings settings)
        {
            current = settings;
            lastText = JsonSettingsFile.Serialize(settings);
            JsonSettingsFile.Save(FilePath, settings);
        }

        // A close with no change touches no disk.
        public void SaveCurrent()
        {
            var text = JsonSettingsFile.Serialize(Current);
            if (text == lastText)
                return;

            try
            {
                JsonSettingsFile.Save(FilePath, Current);
                lastText = text;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // A disk that refuses the write loses the change, the Studio closes in every case.
            }
        }
    }
}
