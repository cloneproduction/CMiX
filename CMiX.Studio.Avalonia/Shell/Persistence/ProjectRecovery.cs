// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using System.Threading.Tasks;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.UI.Language;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HanumanInstitute.MvvmDialogs;
using HanumanInstitute.MvvmDialogs.FileSystem;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;

namespace CMiX.Studio.Avalonia.Shell.Persistence;

// Opens a copy of a project: an Auto Save copy or the last session.
public sealed partial class ProjectRecovery : ObservableObject
{
    private readonly ProjectFile _projectFile;
    private readonly ProjectCopies _copies;
    private readonly IDialogService _dialogService;
    private readonly Log _log;

    public ProjectRecovery(ProjectFile projectFile, ProjectCopies copies, IDialogService dialogService, Log log)
    {
        _projectFile = projectFile;
        _copies = copies;
        _dialogService = dialogService;
        _log = log;
    }

    [RelayCommand]
    private async Task RecoverAutoSave()
    {
        if (!await _projectFile.ConfirmDiscardAsync())
            return;

        var settings = new OpenFileDialogSettings { Filters = ProjectFile.Filters };
        var folder = _copies.Folder;
        if (Directory.Exists(folder))
            settings.SuggestedStartLocation = new DesktopDialogStorageFolder(folder);

        var file = await _dialogService.ShowOpenFileDialogAsync(this, settings);

        var path = file?.LocalPath;
        if (string.IsNullOrWhiteSpace(path))
            return;

        await _projectFile.RecoverProjectFromPath(path);
    }

    [RelayCommand]
    private async Task RecoverLastSession()
    {
        if (await AskForLastSessionAsync() is { } path)
            await _projectFile.RecoverProjectFromPath(path);
    }

    // The path of the last session, after the question about the unsaved changes. Null: no last session, or the user cancelled.
    public async Task<string?> AskForLastSessionAsync()
    {
        var path = ProjectCopyNames.QuitFile(_copies.Folder);
        if (!File.Exists(path))
        {
            _log.Info(UiText.Of("No last session to recover"));
            return null;
        }

        if (!await _projectFile.ConfirmDiscardAsync())
            return null;

        return path;
    }
}
