// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Controls.Pickers;

// One entry that can be picked in a ListGroupedSearch. Value is what the owner gets back.
// An entry that is not enabled shows greyed. It cannot be picked, and the keys skip it.
public sealed record PickerItem(string Text, object? Value = null, bool IsEnabled = true)
{
    // The text that the search reads besides the name. It does not show.
    public string? Path { get; init; }

    // The muted label at the right end of the entry, for example "Filter".
    public string? TypeLabel { get; init; }
}
