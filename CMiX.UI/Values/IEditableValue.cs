// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.UI.Values
{
    // A value editor with an edit box. EditCycle moves the edit mode from one such editor to the next.
    internal interface IEditableValue
    {
        bool IsEditing { get; set; }

        // False for a value that the user cannot change, for example a modulated one.
        bool CanEdit { get; }

        // True for a value that the user cannot change. ValueKeyHints.Of reads it to pick the hints.
        bool IsReadOnly { get; }
    }
}
