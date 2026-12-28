// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;

namespace CMiX.UI.Controls.Pickers;

// A group of entries under one header. The list gives Kind to KindIconKey for the kind icon of each entry with no Kind of its own.
public sealed record PickerGroup(string Header, IReadOnlyList<PickerItem> Items, object? Kind = null)
{
    // The line that the list shows when it opened the group and the group has no item.
    public string? EmptyText { get; init; }

    // True when at least one entry of the group can be picked. The header of a group with none is greyed.
    public bool HasEnabledItems => Items.Any(item => item.IsEnabled);

    // False when the header is empty. The list then shows no header entry.
    public bool HasHeader => !string.IsNullOrEmpty(Header);
}
