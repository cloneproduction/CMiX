// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Input;

namespace CMiX.UI.Controls.Pickers;

// What the keys of a search list need from the list: its entries, its highlight and its search.
internal interface IPickerEntries
{
    int Count { get; }
    int Highlighted { get; }
    bool Searching { get; }
    bool IsUsable(int index);
    void Highlight(int index);
    bool TryActivate(int index, KeyModifiers keyModifiers);
    void ClearSearch();
}
