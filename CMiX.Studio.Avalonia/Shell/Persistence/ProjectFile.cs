// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CMiX.Core.Compositing;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.UI.Language;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HanumanInstitute.MvvmDialogs;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;

namespace CMiX.Studio.Avalonia.Shell.Persistence;

// The project file of the session: its path, the title bar text and the file commands with their dialogs.
public sealed partial class ProjectFile : ObservableObject
{
    public ProjectFile(ProjectSession session, UnsavedChanges unsavedChanges, ProjectPicture picture, IDialogService dialogService,
                                IUnsavedChangesPrompt unsavedChangesPrompt, Log log, LanguageWatcher languageWatcher)
    {
        _session = session;
        _unsavedChanges = unsavedChanges;
        _picture = picture;
        _dialogService = dialogService;
        _unsavedChangesPrompt = unsavedChangesPrompt;
        _log = log;

        languageWatcher.Changed += (_, _) => OnPropertyChanged(nameof(TitleBarText));
    }

    private readonly ProjectSession _session;
    private readonly UnsavedChanges _unsavedChanges;
    private readonly ProjectPicture _picture;
    private readonly IDialogService _dialogService;
    private readonly IUnsavedChangesPrompt _unsavedChangesPrompt;
    private readonly Log _log;

    // Counters. The end of a save changes only the project that it saved, and only the last read that started opens its project.
    private int _openedProjects;
    private int _lastRead;

    // The save before the next one. It never throws.
    private Task<bool> _lastSave = Task.FromResult(true);

    // Another project is open. Raised before the push to the engines.
    public event Action? Replaced;

    public static List<FileFilter> Filters => [new FileFilter(UiText.Of("CMiX Project"), "cmix")];

    private static string OpenAction => UiText.Of("Open Project");

    private static string RecoverAction => UiText.Of("Recover");

    private static string SaveAction => UiText.Of("Save Project");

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
        if (await ConfirmDiscardAsync())
            ClearProject();
    }

    public void ClearProject()
    {
        _session.ClearAll();
        ForgetFile();
        _unsavedChanges.MarkSaved();
        Replaced?.Invoke();
    }

    [RelayCommand]
    private async Task OpenProject()
    {
        if (await AskForFileAsync() is { } path)
            await OpenProjectFromPath(path);
    }

    // Asks about the unsaved changes, then for the file. Null: the user cancelled.
    public async Task<string?> AskForFileAsync()
    {
        if (!await ConfirmDiscardAsync())
            return null;
        var file = await _dialogService.ShowOpenFileDialogAsync(this, new OpenFileDialogSettings { Filters = Filters });
        return string.IsNullOrWhiteSpace(file?.LocalPath) ? null : file.LocalPath;
    }

    public async Task OpenProjectFromPath(string path)
    {
        if (await ReadProjectGuarded(path, OpenAction) is { } model)
            await ReplaceProjectAsync(model, path, OpenAction, UiText.Format("Opened {0}", Path.GetFileName(path)), () => ProjectPath = path);
    }

    // Opens a copy as a project that was never saved: it has no path and unsaved changes.
    public async Task RecoverProjectFromPath(string path)
    {
        if (await ReadProjectGuarded(path, RecoverAction) is { } model)
            await ReplaceProjectAsync(model, path, RecoverAction, UiText.Format("Recovered {0}", Path.GetFileName(path)), _unsavedChanges.MarkUnsaved);
    }

    // The load sends nothing, so a failed load pushes too. A push failure shows in the sync status.
    private async Task ReplaceProjectAsync(ProjectModel model, string path, string action, string doneText, Action setState)
    {
        var failure = LoadProjectWithNoPath(model);
        try
        {
            if (failure is null)
                setState();
            Replaced?.Invoke();
            if (ProjectPath is not null)
                await _picture.ReadFromAsync(path);
        }
        finally
        {
            await _session.PushToPeersAsync();
        }

        // The entry goes to the footer and the popup after the push.
        if (failure is not null)
            LogFailure(action, path, failure);
        else
            _log.Info(doneText);
    }

    // The loaded project is no longer the file: it has no path and unsaved changes, so Save asks for a place.
    public void ClearPath()
    {
        ForgetFile();
        _unsavedChanges.MarkUnsaved();
        Replaced?.Invoke();
    }

    // The session holds another project now: the path and the picture of the one before go away.
    private void ForgetFile()
    {
        _openedProjects++;
        _lastRead++;
        ProjectPath = null;
        _picture.Clear();
    }

    // Null when the file cannot be read: the log has the error. Null too when another read started or another project opened. The loaded project stays.
    private async Task<ProjectModel?> ReadProjectGuarded(string path, string action)
    {
        try
        {
            var read = ++_lastRead;
            var model = await _session.ReadAsync(path);
            return read == _lastRead ? model : null;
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
        ForgetFile();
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
    private Task SaveProject() => WriteOrAskForPath();

    [RelayCommand]
    private Task SaveAsProject() => AskForPathAndWrite();

    private Task<bool> WriteOrAskForPath() =>
        string.IsNullOrWhiteSpace(ProjectPath) ? AskForPathAndWrite() : WriteProjectGuarded(ProjectPath, ProjectPath);

    // True when the file was written. A cancelled dialog or a failed write returns false and keeps the path.
    private async Task<bool> AskForPathAndWrite()
    {
        var file = await _dialogService.ShowSaveFileDialogAsync(this, new SaveFileDialogSettings { Filters = Filters, DefaultExtension = "cmix" });
        return file?.LocalPath is { Length: > 0 } path && await WriteProjectGuarded(path, null);
    }

    // True when the file was written. A success adds an info to the log. A failure adds an error to the footer and the popup and returns false.
    private Task<bool> WriteProjectGuarded(string path, string? expectedPath) => _lastSave = WriteAfterAsync(_lastSave, path, expectedPath);

    // The path and the saved state change only while the project has the expected path. Null: any path, for a Save As.
    private async Task<bool> WriteAfterAsync(Task<bool> saveBefore, string path, string? expectedPath)
    {
        try
        {
            var model = _session.CaptureProject();
            var project = _openedProjects;
            await saveBefore;

            byte[]? picture = null;
            if (project == _openedProjects)
                picture = await _picture.TakeAsync();
            if (picture is null)
                await _session.WriteAsync(model, path);
            else
                await _session.WriteWithPictureAsync(model, path, picture);

            if (project == _openedProjects && (expectedPath is null || expectedPath == ProjectPath))
            {
                ProjectPath = path;
                _unsavedChanges.MarkSaved(model);
            }
            _log.Info(UiText.Format("Saved {0}", Path.GetFileName(path)));
            return true;
        }
        catch (Exception ex)
        {
            LogFailure(SaveAction, path, ex);
            await saveBefore;
            return false;
        }
    }
}
