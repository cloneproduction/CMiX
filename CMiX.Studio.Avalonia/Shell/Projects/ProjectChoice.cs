// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CMiX.UI.Search;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// Decides which projects the start page shows, and in which order. All its work is on the UI thread.
public sealed partial class ProjectChoice : ObservableObject
{
    public const int Shown = 100;

    private readonly RecentProjects recent;
    private readonly ProjectsFolder folder;
    private readonly PinnedProjects pinned;
    private bool isStarted;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedSource))]
    private ProjectSource source = ProjectSource.Recent;

    [ObservableProperty]
    private string searchText = "";

    public ProjectChoice(RecentProjects recent, ProjectsFolder folder, PinnedProjects pinned)
    {
        this.recent = recent;
        this.folder = folder;
        this.pinned = pinned;
        recent.Changed += OnRecentChanged;
        folder.Changed += OnFolderChanged;
        pinned.Changed += UpdatePaths;
    }

    public IReadOnlyList<string> Paths { get; private set; } = [];

    // How many projects the search finds, also the pinned ones and the ones after the first 100.
    public int Total { get; private set; }

    public bool HasMore => Total > Shown;

    public bool HasSource => folder.IsChosen || recent.Paths.Count > 0 || pinned.Paths.Count > 0;

    public string? FolderPath => folder.Path;

    // The source for a list box. It writes null while it changes. Null is no pick.
    public ProjectSource? SelectedSource
    {
        get => Source;
        set
        {
            if (value is { } picked && Enum.IsDefined(picked))
                Source = picked;
        }
    }

    public string? EmptyText { get; private set; }

    public event Action? Changed;

    public bool Contains(string path) =>
        pinned.Paths.Concat(recent.Paths).Concat(folder.Paths).Contains(path, StringComparer.OrdinalIgnoreCase);

    // Reads the folder for the two sources, so its list is ready when the user changes the source.
    public void Refresh()
    {
        folder.Refresh();
        if (!isStarted && folder.IsChosen && recent.Paths.Count == 0)
            Source = ProjectSource.Folder;
        isStarted = true;
        UpdatePaths();
    }

    partial void OnSourceChanged(ProjectSource value) => UpdatePaths();

    partial void OnSearchTextChanged(string value) => UpdatePaths();

    private void OnRecentChanged() => UpdateWhenShown(ProjectSource.Recent);

    private void OnFolderChanged() => UpdateWhenShown(ProjectSource.Folder);

    private void UpdateWhenShown(ProjectSource changed)
    {
        if (Source == changed)
        {
            UpdatePaths();
            return;
        }

        OnPropertyChanged(nameof(HasSource));
        OnPropertyChanged(nameof(FolderPath));
    }

    private void UpdatePaths()
    {
        var sourcePaths = Source == ProjectSource.Folder ? folder.Paths : recent.Paths;
        var paths = pinned.Paths.Concat(sourcePaths).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var found = paths.Where(IsFound).ToList();
        Total = found.Count;
        Paths = [.. found.Take(Shown)];
        EmptyText = ProjectChoiceText.Of(Source, folder, paths.Count, found.Count);
        Changed?.Invoke();
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(HasMore));
        OnPropertyChanged(nameof(HasSource));
        OnPropertyChanged(nameof(FolderPath));
        OnPropertyChanged(nameof(EmptyText));
    }

    private bool IsFound(string path) =>
        SearchRules.MatchesEveryWord(SearchText, Path.GetFileNameWithoutExtension(path), Path.GetDirectoryName(path));
}
