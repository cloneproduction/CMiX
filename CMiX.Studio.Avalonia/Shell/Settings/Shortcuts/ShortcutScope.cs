// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// The entries of one scope, for example "Tree".
public sealed class ShortcutScope
{
    public ShortcutScope(string name, IReadOnlyList<ShortcutEntry> entries)
    {
        Name = name;
        Entries = entries;
    }

    public string Name { get; }

    // The title of the scope in the lists, in English.
    public string Heading => ShortcutCommands.HeadingOf(Name);

    public IReadOnlyList<ShortcutEntry> Entries { get; }
}
