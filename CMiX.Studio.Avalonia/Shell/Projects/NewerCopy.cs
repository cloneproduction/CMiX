// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// The copy of a project that is newer than its file and than the last session, as it was at the start of the Studio.
public sealed class NewerCopy : ObservableObject
{
    private readonly RecentProjects recent;
    private readonly Func<IReadOnlyList<string>, FoundProject?> find;
    private bool isProjectReplaced;

    public NewerCopy(ProjectFile projectFile, RecentProjects recent, ProjectCopies copies) : this(projectFile, recent, projects => Find(copies, projects)) { }

    internal NewerCopy(ProjectFile projectFile, RecentProjects recent, Func<IReadOnlyList<string>, FoundProject?> find)
    {
        this.recent = recent;
        this.find = find;
        projectFile.Replaced += OnReplaced;
    }

    public FoundProject? Copy { get; private set; }

    public bool IsShown => Copy is not null;

    public string? Name => Copy is null || (AutoSaveFolder.IsCopyOfProcess(Copy.Path) && ProjectOf(Copy, recent.Paths) is null) ? null : AutoSaveFolder.ProjectNameOf(Copy.Path);

    public DateTime? SavedAt => Copy?.SavedAt;

    public bool IsOfToday => Copy?.SavedAt.Date == DateTime.Today;

    // Runs one time, before the first Auto Save: a copy of this session is not a newer copy.
    public async Task ReadAsync()
    {
        var projects = recent.Paths;
        // A dead drive can hold a thread for a long time, so the read has its own thread, not one of the pool.
        var found = await Task.Factory.StartNew(() => find(projects), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        if (!isProjectReplaced)
            Show(found);
    }

    private void OnReplaced()
    {
        isProjectReplaced = true;
        Show(null);
    }

    private void Show(FoundProject? copy)
    {
        Copy = copy;
        OnPropertyChanged(string.Empty);
    }

    private static FoundProject? Find(ProjectCopies copies, IReadOnlyList<string> projects)
    {
        if (copies.FindNewestCopy() is not { } copy)
            return null;
        if (ProjectOf(copy, projects) is { } project && !ProjectCopies.IsNewerThan(copy, project))
            return null;
        return copy;
    }

    // Two projects can have the name of the copy. The one that was opened last counts.
    private static string? ProjectOf(FoundProject copy, IReadOnlyList<string> projects) =>
        projects.FirstOrDefault(path => StringComparer.OrdinalIgnoreCase.Equals(Path.GetFileNameWithoutExtension(path), AutoSaveFolder.ProjectNameOf(copy.Path)));
}
