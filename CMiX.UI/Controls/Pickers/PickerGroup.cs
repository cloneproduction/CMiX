// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;

namespace CMiX.UI.Controls.Pickers;

// A group of entries under one header. The list gives Kind to KindIconKey for the kind icon of each entry of the group.
public sealed record PickerGroup(string Header, IReadOnlyList<PickerItem> Items, object? Kind = null)
{
    // True when the header is a sub header: its text is one step in.
    public bool IsSub { get; init; }

    // True when the matches of the group come first in a search.
    public bool RanksFirst { get; init; }

    // True when at least one entry of the group can be picked. A group with none starts closed. Its header is greyed when it has items.
    public bool HasEnabledItems => Items.Any(item => item.IsEnabled);

    // False when the header is empty. The list then shows no header entry, and the group is always open.
    public bool HasHeader => !string.IsNullOrEmpty(Header);

    // The entries that can be picked, at every depth: the items without a Group, in order.
    public IEnumerable<PickerItem> Leaves => Items.SelectMany(item => item.Group?.Leaves ?? [item]);
}
