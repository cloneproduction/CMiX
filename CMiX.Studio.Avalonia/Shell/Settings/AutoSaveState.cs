// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The autosave settings of the Studio (StudioSettings.AutoSave), live, for the timer and the Preferences.
// A change is kept in StudioSettingsFile.Current and saved when the window closes.
public sealed partial class AutoSaveState : ObservableObject
{
    public const int MinMinutes = 1;
    public const int MaxMinutes = 60;

    private readonly StudioSettingsFile? file;

    // With no file, nothing is read or saved.
    public AutoSaveState()
    {
    }

    public AutoSaveState(StudioSettingsFile file) => this.file = file;

    // The default values come from AutoSaveSettings.
    private static readonly AutoSaveSettings Defaults = new();

    [ObservableProperty]
    private bool isEnabled = Defaults.IsEnabled;

    // The time between two copies. It stays from MinMinutes to MaxMinutes.
    [ObservableProperty]
    private int minutes = Defaults.Minutes;

    // The folder that the user chose for the copies. When it is empty, the copies go to the temp folder.
    [ObservableProperty]
    private string folder = Defaults.Folder;

    // A missing or broken file gives the defaults.
    public void Load()
    {
        if (file is null)
            return;

        var settings = file.Load().AutoSave ?? new AutoSaveSettings();
        IsEnabled = settings.IsEnabled;
        Minutes = settings.Minutes;
        Folder = settings.Folder ?? Defaults.Folder;
    }

    partial void OnIsEnabledChanged(bool value) => Change(settings => settings.IsEnabled = value);

    partial void OnMinutesChanged(int value)
    {
        var allowed = Math.Clamp(value, MinMinutes, MaxMinutes);
        if (value != allowed)
        {
            Minutes = allowed;
            return;
        }

        Change(settings => settings.Minutes = value);
    }

    partial void OnFolderChanged(string value) => Change(settings => settings.Folder = value);

    // Changes one key of the current autosave settings. The other keys keep their values.
    private void Change(Action<AutoSaveSettings> change)
    {
        if (file is null)
            return;

        file.Current.AutoSave ??= new AutoSaveSettings();
        change(file.Current.AutoSave);
    }
}
