// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.ViewModels
{
    // The rows of one scope, for example "Tree".
    public sealed class ShortcutScope
    {
        public ShortcutScope(string name, IReadOnlyList<ShortcutRow> rows)
        {
            Name = name;
            Rows = rows;
        }

        public string Name { get; }

        public IReadOnlyList<ShortcutRow> Rows { get; }
    }
}
