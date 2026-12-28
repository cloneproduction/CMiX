// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.UI.Language;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HanumanInstitute.MvvmDialogs;
using HanumanInstitute.MvvmDialogs.FileSystem;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;

namespace CMiX.Studio.Avalonia.Shell.Persistence;

// The project file of the session: its path, the title bar text and the file commands with their dialogs.
public sealed partial class ProjectFile : ObservableObject
{
    public ProjectFile(ProjectSession session, UnsavedChanges unsavedChanges, IDialogService dialogService,
                                IUnsavedChangesPrompt unsavedChangesPrompt, Log log, AutoSaveState autoSaveState,
                                LanguageWatcher languageWatcher, string tempFolder)
    {
        _session = session;
        _unsavedChanges = unsavedChanges;
        _dialogService = dialogService;
        _unsavedChangesPrompt = unsavedChangesPrompt;
        _log = log;
        _autoSaveState = autoSaveState;
        _tempFolder = tempFolder;

        languageWatcher.Changed += (_, _) => OnPropertyChanged(nameof(TitleBarText));
    }

    private readonly ProjectSession _session;
    private readonly UnsavedChanges _unsavedChanges;
    private readonly IDialogService _dialogService;
    private readonly IUnsavedChangesPrompt _unsavedChangesPrompt;
    private readonly Log _log;
    private readonly AutoSaveState _autoSaveState;
    private readonly string _tempFolder;

    private static List<FileFilter> ProjectFilters => [new FileFilter(UiText.Of("CMiX Project"), "cmix")];

    private static string OpenAction => UiText.Of("Open Project");

    private static string RecoverAction => UiText.Of("Recover");

    private static string SaveAction => UiText.Of("Save Project");

    private string CopiesFolder => AutoSaveFolder.Resolve(_autoSaveState.Folder, _tempFolder);

    // One fingerprint of the whole project. A caller reads it once and then asks with AskToDiscardAsync.
    public bool HasUnsavedChanges => _unsavedChanges.HasChanges;

    // The hash of the saved state, for the autosave. Null: the project counts as changed.
    public string? SavedFingerprint => _unsavedChanges.SavedFingerprint;

    // True: the project may be discarded.
    public async Task<bool> ConfirmDiscardAsync() => !HasUnsavedChanges || await AskToDiscardAsync();

    // Asks without a fingerprint check. Save counts only when the file was written, so a cancelled Save As keeps the project.
    public async Task<bool> AskToDiscardAsync() =>
        await _unsavedChangesPrompt.AskAsync() switch
        {
            UnsavedChangesChoice.Save => await WriteOrAskForPath(),
            UnsavedChangesChoice.DontSave => true,
            _ => false
        };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TitleBarText))]
    private string? projectPath;

    public string TitleBarText =>
        string.IsNullOrWhiteSpace(ProjectPath) ? UiText.Of("(Unsaved)") : Path.GetFileName(ProjectPath);

    [RelayCommand]
    private async Task NewProject()
    {
        if (!await ConfirmDiscardAsync())
            return;
        _session.ClearAll();
        ProjectPath = null;
        _unsavedChanges.MarkSaved();
    }

    [RelayCommand]
    private async Task OpenProject()
    {
        if (!await ConfirmDiscardAsync())
            return;
        var file = await _dialogService.ShowOpenFileDialogAsync(this, new OpenFileDialogSettings { Filters = ProjectFilters });

        var path = file?.LocalPath;
        if (string.IsNullOrWhiteSpace(path))
            return;

        await OpenProjectFromPath(path);
    }

    public async Task OpenProjectFromPath(string path)
    {
        var model = await ReadProjectGuarded(path, OpenAction);
        if (model is null)
            return;

        var failure = LoadProjectWithNoPath(model);
        if (failure is null)
            ProjectPath = path;

        // The load sends nothing, so a failed load pushes too. A push failure shows in the sync status.
        await _session.PushToPeersAsync();

        // The entry goes to the footer and the popup after the push.
        if (failure is not null)
            LogFailure(OpenAction, path, failure);
        else
            _log.Info(UiText.Format("Opened {0}", Path.GetFileName(path)));
    }

    // Opens a copy as a project that was never saved: it has no path and unsaved changes.
    public async Task RecoverProjectFromPath(string path)
    {
        var model = await ReadProjectGuarded(path, RecoverAction);
        if (model is null)
            return;

        var failure = LoadProjectWithNoPath(model);
        if (failure is null)
            _unsavedChanges.MarkUnsaved();

        await _session.PushToPeersAsync();

        if (failure is not null)
            LogFailure(RecoverAction, path, failure);
        else
            _log.Info(UiText.Format("Recovered {0}", Path.GetFileName(path)));
    }

    // The loaded project is no longer the file: it has no path and unsaved changes, so Save asks for a place.
    public void ClearPath()
    {
        ProjectPath = null;
        _unsavedChanges.MarkUnsaved();
    }

    // Null when the file cannot be read. The log then has the error, and the loaded project stays.
    private async Task<ProjectModel?> ReadProjectGuarded(string path, string action)
    {
        try
        {
            return await _session.ReadAsync(path);
        }
        catch (Exception ex)
        {
            LogFailure(action, path, ex);
            return null;
        }
    }

    // Gives the exception of a failed load, else null. A failed load leaves an empty session, which is the saved state with no path.
    private Exception? LoadProjectWithNoPath(ProjectModel model)
    {
        ProjectPath = null;
        try
        {
            _session.LoadProject(model);
            return null;
        }
        catch (Exception ex)
        {
            return ex;
        }
        finally
        {
            _unsavedChanges.MarkSaved();
        }
    }

    private void LogFailure(string action, string path, Exception ex) =>
        _log.ErrorOfAction(UiText.Format("{0}: {1}: {2}", action, Path.GetFileName(path), ex.Message));

    [RelayCommand]
    private async Task RecoverAutoSave()
    {
        if (!await ConfirmDiscardAsync())
            return;

        var settings = new OpenFileDialogSettings { Filters = ProjectFilters };
        var folder = CopiesFolder;
        if (Directory.Exists(folder))
            settings.SuggestedStartLocation = new DesktopDialogStorageFolder(folder);

        var file = await _dialogService.ShowOpenFileDialogAsync(this, settings);

        var path = file?.LocalPath;
        if (string.IsNullOrWhiteSpace(path))
            return;

        await RecoverProjectFromPath(path);
    }

    [RelayCommand]
    private async Task RecoverLastSession()
    {
        var path = AutoSaveFolder.QuitFile(CopiesFolder);
        if (!File.Exists(path))
        {
            _log.Info(UiText.Of("No last session to recover"));
            return;
        }

        if (!await ConfirmDiscardAsync())
            return;

        await RecoverProjectFromPath(path);
    }

    // Keeps the project for RecoverLastSession. The caller closes the window next, so it writes on this thread.
    public void WriteLastSession()
    {
        try
        {
            var folder = CopiesFolder;
            Directory.CreateDirectory(folder);
            ProjectSerializer.Save(_session.CaptureProject(), AutoSaveFolder.QuitFile(folder));
        }
        catch
        {
            // A failed write must never stop the close of the window.
        }
    }

    [RelayCommand]
    private Task SaveProject() => WriteOrAskForPath();

    [RelayCommand]
    private Task SaveAsProject() => AskForPathAndWrite();

    private Task<bool> WriteOrAskForPath() =>
        string.IsNullOrWhiteSpace(ProjectPath) ? AskForPathAndWrite() : WriteProjectGuarded(ProjectPath);

    // True when the file was written. A cancelled dialog or a failed write returns false and keeps the path.
    private async Task<bool> AskForPathAndWrite()
    {
        var file = await _dialogService.ShowSaveFileDialogAsync(this, new SaveFileDialogSettings
        {
            Filters = ProjectFilters,
            DefaultExtension = "cmix"
        });

        var path = file?.LocalPath;
        if (string.IsNullOrWhiteSpace(path))
            return false;

        if (!await WriteProjectGuarded(path))
            return false;
        ProjectPath = path;
        return true;
    }

    // True when the file was written. A success adds an info to the log. A failure adds an error to the footer and the popup and returns false.
    private async Task<bool> WriteProjectGuarded(string path)
    {
        try
        {
            var model = _session.CaptureProject();
            await _session.WriteAsync(model, path);
            _unsavedChanges.MarkSaved(model);
            _log.Info(UiText.Format("Saved {0}", Path.GetFileName(path)));
            return true;
        }
        catch (Exception ex)
        {
            LogFailure(SaveAction, path, ex);
            return false;
        }
    }
}
