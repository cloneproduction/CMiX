// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CMiX.Studio.Avalonia.Shell.Settings;

namespace CMiX.Studio.Avalonia.Shell.Projects;

// The projects that the user pinned on the start page, the newest pin first.
public sealed class PinnedProjects
{
    private readonly SettingsFile<StartPageSettings> file;

    public PinnedProjects(SettingsFile<StartPageSettings> file) => this.file = file;

    // The user can edit the file, so the list or an entry can be null, and an entry can be empty or be there two times.
    public IReadOnlyList<string> Paths =>
        (file.Current.PinnedProjects ?? [])
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    public event Action? Changed;

    public bool Contains(string path) => Paths.Contains(path, StringComparer.OrdinalIgnoreCase);

    public void Toggle(string path)
    {
        if (Contains(path))
        {
            Remove(path);
            return;
        }

        file.Change(settings => (settings.PinnedProjects ??= []).Insert(0, path));
        Changed?.Invoke();
    }

    public void Remove(string path)
    {
        if (!Contains(path))
            return;

        file.Change(settings => settings.PinnedProjects.RemoveAll(other => StringComparer.OrdinalIgnoreCase.Equals(other, path)));
        Changed?.Invoke();
    }
}
