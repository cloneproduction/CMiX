// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;

namespace CMiX.UI.Controls.Pickers;

// One entry of a ListGroupedSearch. Group is the group of the list that holds the entry. A header entry has no Item.
internal sealed record PickerEntry(PickerGroup Group, PickerItem? Item, ContentControl Visual)
{
    // An item that is enabled can be highlighted, clicked and picked. A header and an item that is not enabled cannot.
    public bool IsUsable => Item is { IsEnabled: true };

    // True when the item holds the value. No entry holds null.
    public bool HasValue(object? value) => Item is not null && value is not null && Equals(Item.Value, value);
}
