// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

// A part of the Studio where the user presses a key, for example the tree.
public sealed class ShortcutPlace
{
    internal ShortcutPlace(string name, IReadOnlyList<IReadOnlyList<ShortcutScope>> columns)
    {
        Name = name;
        Columns = columns;
    }

    public string Name { get; }

    // The scopes that work in this place, in the columns of the lists. The global scopes are the last column.
    public IReadOnlyList<IReadOnlyList<ShortcutScope>> Columns { get; }
}
