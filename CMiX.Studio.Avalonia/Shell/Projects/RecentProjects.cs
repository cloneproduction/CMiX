// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// The projects that this PC opened or saved, the newest first.
public sealed class RecentProjects
{
    public const int Kept = 20;

    private readonly ProjectFile projectFile;
    private readonly SettingsFile<StartPageSettings> file;
    private readonly TimeProvider time;

    public RecentProjects(ProjectFile projectFile, SettingsFile<StartPageSettings> file, TimeProvider time)
    {
        this.projectFile = projectFile;
        this.file = file;
        this.time = time;
    }

    // A null in the file gives a null list.
    public IReadOnlyList<RecentProjectSettings> Items => file.Current.RecentProjects ?? [];

    // The user can edit the file, so an entry can be null, have no path or be there two times.
    public IReadOnlyList<string> Paths =>
        Items.Select(project => project?.Path)
            .OfType<string>()
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    public event Action? Changed;

    public void Attach() => projectFile.PropertyChanged += OnProjectFileChanged;

    // The file of the project stays.
    public void Remove(string path)
    {
        file.Change(settings => settings.RecentProjects?.RemoveAll(other => StringComparer.OrdinalIgnoreCase.Equals(other?.Path, path)));
        Changed?.Invoke();
    }

    private void OnProjectFileChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ProjectFile.ProjectPath) && !string.IsNullOrWhiteSpace(projectFile.ProjectPath))
            Remember(Path.GetFullPath(projectFile.ProjectPath));
    }

    private void Remember(string path)
    {
        var project = new RecentProjectSettings { Path = path, OpenedAt = time.GetUtcNow() };
        file.Change(settings => PutFirst(settings.RecentProjects ??= [], project));
        Changed?.Invoke();
    }

    // The user can edit the file, so an entry can be null.
    private static void PutFirst(List<RecentProjectSettings> projects, RecentProjectSettings project)
    {
        projects.RemoveAll(other => StringComparer.OrdinalIgnoreCase.Equals(other?.Path, project.Path));
        projects.Insert(0, project);
        if (projects.Count > Kept)
            projects.RemoveRange(Kept, projects.Count - Kept);
    }
}
