// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The settings of a user who has no settings file.
public sealed class FirstSettings
{
    private readonly string programFolder;

    public FirstSettings(string userFolder, string programFolder) => this.programFolder = programFolder;

    // Reads the file next to the program at each call. Null when it is missing or cannot be read.
    public StudioSettings? Studio() =>
        JsonSettingsFile.Read<StudioSettings>(Path.Combine(programFolder, StudioSettings.FileName));
}
