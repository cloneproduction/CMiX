// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// Decides which projects the start page shows, and in which order. All its work is on the UI thread.
public sealed partial class ProjectChoice : ObservableObject
{
    public const int Shown = 100;

    private readonly RecentProjects recent;
    private readonly ProjectsFolder folder;

    [ObservableProperty]
    private ProjectSource source = ProjectSource.Recent;

    public ProjectChoice(RecentProjects recent, ProjectsFolder folder)
    {
        this.recent = recent;
        this.folder = folder;
        recent.Changed += OnRecentChanged;
        folder.Changed += OnFolderChanged;
    }

    // Empty before the first Refresh or the first change.
    public IReadOnlyList<string> Paths { get; private set; } = [];

    // How many projects the source has, also the ones after the first 100.
    public int Total { get; private set; }

    public event Action? Changed;

    // Reads the folder for the two sources, so its list is ready when the user changes the source.
    public void Refresh()
    {
        folder.Refresh();
        UpdatePaths();
    }

    partial void OnSourceChanged(ProjectSource value) => UpdatePaths();

    private void OnRecentChanged()
    {
        if (Source == ProjectSource.Recent)
            UpdatePaths();
    }

    private void OnFolderChanged()
    {
        if (Source == ProjectSource.Folder)
            UpdatePaths();
    }

    private void UpdatePaths()
    {
        var paths = Source switch
        {
            ProjectSource.Folder => folder.Items.Select(project => project.Path).ToList(),
            _ => RecentPaths()
        };
        Total = paths.Count;
        Paths = [.. paths.Take(Shown)];
        Changed?.Invoke();
    }

    // The user can edit the file, so an entry can be null, have no path or be there two times.
    private List<string> RecentPaths() =>
        recent.Items.Select(project => project?.Path)
            .OfType<string>()
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
}
