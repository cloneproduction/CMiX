// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Shell.Persistence;

// Writes a copy of a project with unsaved changes at each period of the timer, when the project or the path of the copy changed since the last copy.
public sealed class AutoSave
{
    private readonly ProjectSession session;
    private readonly ProjectFile projectFile;
    private readonly AutoSaveState state;
    private readonly Log log;
    private readonly TimeProvider time;
    private readonly ProjectCopies copies;
    private readonly int processId;
    private readonly Func<ProjectModel, string, Task> write;

    private ITimer? timer;
    private string? lastWrittenHash;
    private string? lastWrittenPath;
    private bool isWriting;
    private bool hasFailed;

    public AutoSave(ProjectSession session, ProjectFile projectFile, AutoSaveState state, Log log, TimeProvider time,
                    ProjectCopies copies, int processId)
        : this(session, projectFile, state, log, time, copies, processId, session.WriteAsync)
    {
    }

    // A test replaces the write.
    public AutoSave(ProjectSession session, ProjectFile projectFile, AutoSaveState state, Log log, TimeProvider time,
                    ProjectCopies copies, int processId, Func<ProjectModel, string, Task> write)
    {
        this.session = session;
        this.projectFile = projectFile;
        this.state = state;
        this.log = log;
        this.time = time;
        this.copies = copies;
        this.processId = processId;
        this.write = write;
    }

    // Ends after the warning about the chosen folder, if any.
    internal Task FolderCheck { get; private set; } = Task.CompletedTask;

    public void Attach()
    {
        if (timer is not null)
            return;

        StartTimer();
        state.PropertyChanged += OnStateChanged;
        FolderCheck = WarnMissingFolderAsync(state.Folder);
    }

    public void Detach()
    {
        state.PropertyChanged -= OnStateChanged;
        StopTimer();
    }

    // The crash copy and the last session use the folder too, so the warning also comes when Auto Save is off.
    private async Task WarnMissingFolderAsync(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
            return;

        var exists = await OwnThread.Run(() => Directory.Exists(folder));
        // The user can choose another folder during the check.
        if (exists || timer is null || state.Folder != folder)
            return;

        log.Warning(UiText.Format("Auto Save: the folder {0} does not exist. The copies go to the temp folder.", folder));
    }

    // Runs on the UI thread. It never throws.
    public async Task TickAsync()
    {
        if (!state.IsEnabled || isWriting)
            return;

        isWriting = true;
        try
        {
            var model = session.CaptureProject();
            var projectPath = projectFile.ProjectPath;
            var savedHash = projectFile.SavedFingerprint;
            await Task.Run(() => WriteWhenChangedAsync(model, projectPath, savedHash));
        }
        catch (Exception ex)
        {
            LogFirstFailure(ex);
        }
        finally
        {
            isWriting = false;
        }
    }

    private async Task WriteWhenChangedAsync(ProjectModel model, string? projectPath, string? savedHash)
    {
        var hash = ProjectStateHash.ComputeWithoutSelection(model);
        // A project with no unsaved change gets no copy, so the copy of a crash stays after Open.
        if (hash == savedHash)
            return;

        var folder = copies.Folder;
        var path = ProjectCopyNames.CopyOf(folder, projectPath, processId);
        if (hash == lastWrittenHash && path == lastWrittenPath)
            return;

        Directory.CreateDirectory(folder);
        await write(model, path);
        lastWrittenHash = hash;
        lastWrittenPath = path;
        hasFailed = false;
    }

    // A second failure in a row adds no entry, so the Log does not fill during a show.
    private void LogFirstFailure(Exception ex)
    {
        if (hasFailed)
            return;

        hasFailed = true;
        log.Error(UiText.Format("Auto Save: {0}", ex.Message));
    }

    private void OnStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(AutoSaveState.Minutes))
            return;

        StopTimer();
        StartTimer();
    }

    private void StartTimer()
    {
        var period = TimeSpan.FromMinutes(state.Minutes);
        timer = time.CreateTimer(_ => Dispatcher.UIThread.Post(OnTimer), null, period, period);
    }

    private void StopTimer()
    {
        timer?.Dispose();
        timer = null;
    }

    // A post that arrives after Detach does nothing.
    private void OnTimer()
    {
        if (timer is not null)
            _ = TickAsync();
    }
}
