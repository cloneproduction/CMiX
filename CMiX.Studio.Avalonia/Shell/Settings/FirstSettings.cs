// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;
using System.Text.Json;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The settings of a user who has no settings file. The values of studio-settings.json move one time.
public sealed class FirstSettings
{
    private readonly string userFolder;
    private readonly string programFolder;
    private readonly Lazy<string?> oldText;

    public FirstSettings(string userFolder, string programFolder)
    {
        this.userFolder = userFolder;
        this.programFolder = programFolder;
        oldText = new Lazy<string?>(ReadOldText);
    }

    // Without old settings, the connection.json next to the program. Null when it cannot be read.
    public ConnectionSettings? Connection()
    {
        var old = OldSettings();
        if (old is null)
            return JsonSettingsFile.Read<ConnectionSettings>(Path.Combine(programFolder, ConnectionSettings.FileName));

        return new ConnectionSettings { Redis = old.Redis };
    }

    // Null without old settings.
    public PreferencesSettings? Preferences()
    {
        var old = OldSettings();
        if (old is null)
            return null;

        return new PreferencesSettings { Interface = PreferencesOf(old.Interface), AutoSave = old.AutoSave };
    }

    // Null without old settings.
    public StateSettings? State()
    {
        var old = OldSettings();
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

    // A new object at each call, so two callers never share a value. The first call decides for all of them.
    private StudioSettings? OldSettings()
    {
        if (oldText.Value is null)
            return null;

        return JsonSerializer.Deserialize<StudioSettings>(oldText.Value);
    }

    // Null when the move is done, or when the old file is missing or cannot be read.
    private string? ReadOldText()
    {
        if (IsMoved())
            return null;

        var old = JsonSettingsFile.Read<StudioSettings>(OldPath());
        if (old is null)
            return null;

        return JsonSettingsFile.Serialize(old);
    }

    // connection.json does not count: an earlier build wrote it before the other two files existed.
    private bool IsMoved() =>
        File.Exists(Path.Combine(userFolder, PreferencesSettings.FileName)) ||
        File.Exists(Path.Combine(userFolder, StateSettings.FileName));

    // A damaged file of the user also wins: the file next to the program can name another Redis.
    private string OldPath()
    {
        var userPath = Path.Combine(userFolder, StudioSettings.FileName);
        if (File.Exists(userPath))
            return userPath;

        return Path.Combine(programFolder, StudioSettings.FileName);
    }
}
