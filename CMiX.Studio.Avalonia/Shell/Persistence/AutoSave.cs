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

namespace CMiX.Studio.Avalonia.Shell.Persistence;

// Writes a copy of the project at each period of the timer, when the project or the path of the copy changed since the last copy.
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
            await Task.Run(() => WriteWhenChangedAsync(model, projectPath, chosenFolder));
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

    private async Task WriteWhenChangedAsync(ProjectModel model, string? projectPath, string chosenFolder)
    {
        var hash = ProjectStateHash.Compute(model);
        var folder = AutoSaveFolder.Resolve(chosenFolder, tempFolder);
        var path = CopyPath(folder, projectPath);
        if (hash == lastWrittenHash && path == lastWrittenPath)
            return;

        Directory.CreateDirectory(folder);
        await write(model, path);
        lastWrittenHash = hash;
        lastWrittenPath = path;
        hasFailed = false;
    }

    private string CopyPath(string folder, string? projectPath)
    {
        if (string.IsNullOrWhiteSpace(projectPath))
            return AutoSaveFolder.CopyOfProcess(folder, processId);

        return AutoSaveFolder.CopyOfProject(folder, projectPath);
    }

    // A second failure in a row adds no entry, so the Log does not fill during a show.
    private void LogFirstFailure(Exception ex)
    {
        if (hasFailed)
            return;

        hasFailed = true;
        log.Error($"Auto Save: {ex.Message}");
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
