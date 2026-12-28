// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// The entries of one scope, for example "Tree".
public sealed class ShortcutScope : ObservableObject
{
    private bool isExpanded = true;

    public ShortcutScope(string name, IReadOnlyList<ShortcutEntry> entries)
    {
        Name = name;
        Entries = entries;
    }

    public string Name { get; }

    // The header of the card of the scope, in English.
    public string Heading => ShortcutCommands.HeadingOf(Name);

    public IReadOnlyList<ShortcutEntry> Entries { get; }

    public bool IsExpanded
    {
        get => isExpanded;
        set => SetProperty(ref isExpanded, value);
    }
}
