// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Shell.Settings;

// The projects folder of the start page (StartPageSettings.ProjectsFolder), live, for the Preferences.
// A change goes through SettingsFile.Change.
public sealed partial class StartPageState : ObservableObject
{
    private readonly SettingsFile<StartPageSettings> file;

    public StartPageState(SettingsFile<StartPageSettings> file) => this.file = file;

    // When it is empty, the user chose no folder.
    [ObservableProperty]
    private string projectsFolder = "";

    public void Load() => ProjectsFolder = file.Current.ProjectsFolder ?? "";

    [RelayCommand]
    private void ResetProjectsFolder() => ProjectsFolder = "";

    private readonly ObservableCollection<ProjectsFolderChoice> folderChoices = [new("None", "")];

    // None, then the last folder that the user chose, if any.
    // That folder stays after a pick of None: a combo box fails when its list loses an item during a pick.
    public IReadOnlyList<ProjectsFolderChoice> FolderChoices => folderChoices;

    // A combo box writes null while its list changes. Null is no pick.
    public ProjectsFolderChoice? SelectedFolderChoice
    {
        get
        {
            if (string.IsNullOrWhiteSpace(ProjectsFolder))
                return folderChoices[0];

            return folderChoices[^1];
        }
        set
        {
            if (value is not null)
                ProjectsFolder = value.Path;
        }
    }

    public void ChooseFolder(string path) => ProjectsFolder = path;

    partial void OnProjectsFolderChanged(string value)
    {
        file.Change(settings => settings.ProjectsFolder = value);
        if (!string.IsNullOrWhiteSpace(value))
            ShowChosenFolder(new ProjectsFolderChoice(value, value));

        OnPropertyChanged(nameof(SelectedFolderChoice));
    }

    private void ShowChosenFolder(ProjectsFolderChoice chosen)
    {
        if (folderChoices.Contains(chosen))
            return;

        if (folderChoices.Count > 1)
            folderChoices.RemoveAt(1);

        folderChoices.Add(chosen);
    }
}
