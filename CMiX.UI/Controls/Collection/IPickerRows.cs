// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Controls.Collection
{
    // What the keys of a search list need from the list: its rows, its highlight and its search.
    public interface IPickerRows
    {
        int Count { get; }
        int Highlighted { get; }
        bool Searching { get; }
        bool IsUsable(int index);
        void Highlight(int index);
        bool TryActivate(int index);
        void ClearSearch();
    }
}
