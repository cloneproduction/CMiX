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
    private readonly string tempFolder;
    private readonly int processId;
    private readonly Func<ProjectModel, string, Task> write;

    private ITimer? timer;
    private string? lastWrittenHash;
    private string? lastWrittenPath;
    private bool isWriting;
    private bool hasFailed;

    public AutoSave(ProjectSession session, ProjectFile projectFile, AutoSaveState state, Log log, TimeProvider time,
                    string tempFolder, int processId)
        : this(session, projectFile, state, log, time, tempFolder, processId, session.WriteAsync)
    {
    }

    // A test replaces the write.
    public AutoSave(ProjectSession session, ProjectFile projectFile, AutoSaveState state, Log log, TimeProvider time,
                    string tempFolder, int processId, Func<ProjectModel, string, Task> write)
    {
        this.session = session;
        this.projectFile = projectFile;
        this.state = state;
        this.log = log;
        this.time = time;
        this.tempFolder = tempFolder;
        this.processId = processId;
        this.write = write;
    }

    public void Attach()
    {
        if (timer is not null)
            return;

        StartTimer();
        state.PropertyChanged += OnStateChanged;
    }

    public void Detach()
    {
        state.PropertyChanged -= OnStateChanged;
        StopTimer();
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
            var chosenFolder = state.Folder;
            var savedHash = projectFile.SavedFingerprint;
            await Task.Run(() => WriteWhenChangedAsync(model, projectPath, chosenFolder, savedHash));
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

    private async Task WriteWhenChangedAsync(ProjectModel model, string? projectPath, string chosenFolder, string? savedHash)
    {
        var hash = ProjectStateHash.ComputeWithoutSelection(model);
        // A project with no unsaved change gets no copy, so the copy of a crash stays after Open.
        if (hash == savedHash)
            return;

        var folder = AutoSaveFolder.Resolve(chosenFolder, tempFolder);
        var path = AutoSaveFolder.CopyOf(folder, projectPath, processId);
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
