// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// The project files of the projects folder and its subfolders, the newest first. All its work is on the UI thread, only the search is on another thread.
public sealed class ProjectsFolder
{
    private readonly StartPageState state;
    private readonly Func<string, IReadOnlyList<FoundProject>> read;
    private bool isInUse;
    private bool isReadAgainNeeded;
    private object? currentRead;

    public ProjectsFolder(StartPageState state) : this(state, Read) { }

    internal ProjectsFolder(StartPageState state, Func<string, IReadOnlyList<FoundProject>> read)
    {
        this.state = state;
        this.read = read;
        state.PropertyChanged += OnStateChanged;
    }

    public IReadOnlyList<FoundProject> Items { get; private set; } = [];

    public event Action? Changed;

    public void Refresh()
    {
        isInUse = true;
        if (currentRead is null)
            _ = ReadAsync(state.ProjectsFolder);
        else
            isReadAgainNeeded = true;
    }

    // The old read can hang, so the new folder does not wait for it.
    private void OnStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(StartPageState.ProjectsFolder) || !isInUse)
            return;

        Items = [];
        Changed?.Invoke();
        _ = ReadAsync(state.ProjectsFolder);
    }

    private async Task ReadAsync(string folder)
    {
        var thisRead = currentRead = new object();
        isReadAgainNeeded = false;

        // A dead drive can hold a thread for a long time, so the read has its own thread, not one of the pool.
        var found = await Task.Factory.StartNew(() => read(folder), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        if (currentRead != thisRead)
            return;

        currentRead = null;
        Items = found;
        Changed?.Invoke();
        if (isReadAgainNeeded)
            _ = ReadAsync(state.ProjectsFolder);
    }

    // An empty path throws too, so no folder gives no project.
    private static IReadOnlyList<FoundProject> Read(string folder)
    {
        try
        {
            return [.. new DirectoryInfo(folder).EnumerateFiles("*.cmix", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true })
                .Where(file => !AutoSaveFolder.IsCopy(file.Name))
                .Select(file => new FoundProject(file.FullName, file.LastWriteTime))
                .OrderByDescending(project => project.SavedAt)];
        }
        catch (Exception ex) when (JsonSettingsFile.IsFileError(ex))
        {
            return [];
        }
    }
}
