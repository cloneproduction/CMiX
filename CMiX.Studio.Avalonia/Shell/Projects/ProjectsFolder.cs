// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Settings;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// The project files of the projects folder, the newest first. All its work is on the UI thread, only the search is on another thread.
public sealed class ProjectsFolder
{
    private readonly StartPageState state;
    private readonly Func<string, Task<IReadOnlyList<FoundProject>>> read;
    private bool isInUse;
    private bool isReadAgainNeeded;
    private object? currentRead;

    public ProjectsFolder(StartPageState state) : this(state, ProjectsFolderSearch.Run) { }

    internal ProjectsFolder(StartPageState state, Func<string, IReadOnlyList<FoundProject>> read)
        : this(state, folder => OwnThread.Run(() => read(folder))) { }

    internal ProjectsFolder(StartPageState state, Func<string, Task<IReadOnlyList<FoundProject>>> read)
    {
        this.state = state;
        this.read = read;
        state.PropertyChanged += OnStateChanged;
    }

    public IReadOnlyList<FoundProject> Items { get; private set; } = [];

    public IReadOnlyList<string> Paths => Items.Select(project => project.Path).ToList();

    public bool IsChosen => !string.IsNullOrWhiteSpace(state.ProjectsFolder);

    // Null: the user chose no folder.
    public string? Path => IsChosen ? state.ProjectsFolder : null;

    public bool IsReading => currentRead is not null || isReadAgainNeeded;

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
        _ = ReadAsync(state.ProjectsFolder);
        Changed?.Invoke();
    }

    private async Task ReadAsync(string folder)
    {
        var thisRead = currentRead = new object();
        isReadAgainNeeded = false;

        // Also a read that already ended gives its result only after the caller returns. Until then IsReading is true.
        var found = await read(folder).ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.ForceYielding);
        if (currentRead != thisRead)
            return;

        currentRead = null;
        Items = found;
        Changed?.Invoke();
        if (isReadAgainNeeded)
            _ = ReadAsync(state.ProjectsFolder);
    }
}
