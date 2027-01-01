// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The settings of a user who has no settings file.
public sealed class FirstSettings
{
    private readonly string userPath;
    private readonly string programPath;

    public FirstSettings(string userFolder, string programFolder)
    {
        userPath = Path.Combine(userFolder, StudioSettings.FileName);
        programPath = Path.Combine(programFolder, StudioSettings.FileName);
    }

    // Reads studio-settings.json at each call. Null when it is missing or cannot be read.
    public ConnectionSettings? Connection()
    {
        var old = JsonSettingsFile.Read<StudioSettings>(OldPath());
        if (old is null)
            return null;

        return new ConnectionSettings { Redis = old.Redis };
    }

    // Reads studio-settings.json at each call. Null when it is missing or cannot be read.
    public PreferencesSettings? Preferences()
    {
        var old = JsonSettingsFile.Read<StudioSettings>(OldPath());
        if (old is null)
            return null;

        return new PreferencesSettings { Interface = PreferencesOf(old.Interface), AutoSave = old.AutoSave };
    }

    // Reads studio-settings.json at each call. Null when it is missing or cannot be read.
    public StateSettings? State()
    {
        var old = JsonSettingsFile.Read<StudioSettings>(OldPath());
        if (old is null)
            return null;

        return StateOf(old.Interface);
    }

    // The unknown keys go into preferences.json only. Null gives the defaults.
    private static StateSettings StateOf(StudioInterfaceSettings? old)
    {
        if (old is null)
            return new StateSettings();

        return new StateSettings
        {
            EngineListCount = old.EngineListCount,
            Areas = old.Areas,
            RecentAdds = old.RecentAdds
        };
    }

    // The areas, the last added types and the engine count are no preferences. Null gives the defaults.
    private static InterfaceSettings PreferencesOf(StudioInterfaceSettings? old)
    {
        if (old is null)
            return new InterfaceSettings();

        return new InterfaceSettings
        {
            ShowKeyHints = old.ShowKeyHints,
            ShowStartPage = old.ShowStartPage,
            LogRenderList = old.LogRenderList,
            Language = old.Language,
            ExtensionData = old.ExtensionData
        };
    }

    // A damaged file of the user also wins: the file next to the program can name another Redis.
    private string OldPath()
    {
        if (File.Exists(userPath))
            return userPath;

        return programPath;
    }
}
