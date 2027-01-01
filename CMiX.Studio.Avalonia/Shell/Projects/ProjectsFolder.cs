// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.IO.Enumeration;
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

    public ProjectsFolder(StartPageState state) : this(state, folder => ReadOr([], folder, Search)) { }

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
        isReadAgainNeeded = currentRead is not null;
        if (!isReadAgainNeeded)
            _ = ReadAsync(state.ProjectsFolder);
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

    // A link to a parent folder would give each project many times. A folder of a cloud drive can be a ReparsePoint and no link.
    private static IReadOnlyList<FoundProject> Search(string folder) =>
        [.. new FileSystemEnumerable<FoundProject>(new DirectoryInfo(folder).FullName, (ref entry) => new FoundProject(entry.ToFullPath(), entry.LastWriteTimeUtc.LocalDateTime), new() { RecurseSubdirectories = true, IgnoreInaccessible = true })
        {
            ShouldIncludePredicate = (ref entry) => !entry.IsDirectory && FileSystemName.MatchesSimpleExpression("*.cmix", entry.FileName),
            ShouldRecursePredicate = (ref entry) => !entry.Attributes.HasFlag(FileAttributes.ReparsePoint) || ReadOr(false, entry.ToFileSystemInfo(), info => info.LinkTarget is null),
        }.Where(project => !AutoSaveFolder.IsCopy(project.Path)).OrderByDescending(project => project.SavedAt)];

    private static TResult ReadOr<T, TResult>(TResult other, T source, Func<T, TResult> read)
    {
        try
        {
            return read(source);
        }
        catch (Exception ex) when (JsonSettingsFile.IsFileError(ex))
        {
            return other;
        }
    }
}
