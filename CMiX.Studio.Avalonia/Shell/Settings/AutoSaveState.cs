// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The autosave settings of the Studio (StudioSettings.AutoSave), live, for the timer and the Preferences.
// A change goes through SettingsFile.Change.
public sealed partial class AutoSaveState : ObservableObject
{
    public const int MinMinutes = 1;
    public const int MaxMinutes = 60;

    private readonly SettingsFile<StudioSettings>? file;

    // With no file, nothing is read or saved.
    public AutoSaveState()
    {
    }

    public AutoSaveState(SettingsFile<StudioSettings> file) => this.file = file;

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

        var settings = file.Current.AutoSave ?? new AutoSaveSettings();
        IsEnabled = settings.IsEnabled;
        Minutes = settings.Minutes;
        Folder = settings.Folder ?? Defaults.Folder;
    }

    [RelayCommand]
    private void ResetMinutes() => Minutes = Defaults.Minutes;

    [RelayCommand]
    private void ResetFolder() => Folder = Defaults.Folder;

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

    private readonly ObservableCollection<AutoSaveFolderChoice> folderChoices = [new("Windows Temp", "")];

    // The temp folder of Windows, then the last folder that the user chose, if any.
    // That folder stays after a pick of the temp folder: a combo box fails when its list loses an item during a pick.
    public IReadOnlyList<AutoSaveFolderChoice> FolderChoices => folderChoices;

    // A combo box writes null while its list changes. Null is no pick.
    public AutoSaveFolderChoice? SelectedFolderChoice
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Folder))
                return folderChoices[0];

            return folderChoices[^1];
        }
        set
        {
            if (value is not null)
                Folder = value.Path;
        }
    }

    public void ChooseFolder(string path) => Folder = path;

    partial void OnFolderChanged(string value)
    {
        Change(settings => settings.Folder = value);
        if (!string.IsNullOrWhiteSpace(value))
            ShowChosenFolder(new AutoSaveFolderChoice(value, value));

        OnPropertyChanged(nameof(SelectedFolderChoice));
    }

    private void ShowChosenFolder(AutoSaveFolderChoice chosen)
    {
        if (folderChoices.Contains(chosen))
            return;

        if (folderChoices.Count > 1)
            folderChoices.RemoveAt(1);

        folderChoices.Add(chosen);
    }

    // Changes one key of the current autosave settings. The other keys keep their values.
    private void Change(Action<AutoSaveSettings> change)
    {
        if (file is null)
            return;

        file.Change(settings => change(settings.AutoSave ??= new AutoSaveSettings()));
    }
}
