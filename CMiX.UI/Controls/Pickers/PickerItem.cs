// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Controls.Pickers;

// One entry that can be picked in a ListGroupedSearch. Value is what the owner gets back.
// An entry that is not enabled shows greyed. It cannot be picked, and the keys skip it.
public sealed record PickerItem(string Text, object? Value = null, bool IsEnabled = true)
{
    // The English name of the entry. The search reads it as a name in every language. It does not show.
    public string? EnglishText { get; init; }

    // The names of the headers above the entry. The search reads them after the names. They do not show.
    public string? Path { get; init; }

    // The muted label at the right end of the entry, for example "Filter".
    public string? TypeLabel { get; init; }

    // The list gives it to KindIconKey for the kind icon of the entry. Null takes the Kind of the group.
    public object? Kind { get; init; }

    // A pick of an entry with a group shows the items of the group in the same list. It does not raise Picked.
    public PickerGroup? Group { get; init; }
}
