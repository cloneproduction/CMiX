// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Input;

namespace CMiX.UI.Controls.Pickers;

// The entry that the user picked, its group, and the keys that the user held.
public sealed class PickerPickedEventArgs : EventArgs
{
    public PickerPickedEventArgs(PickerGroup group, PickerItem item, KeyModifiers keyModifiers)
    {
        Group = group;
        Item = item;
        KeyModifiers = keyModifiers;
    }

    public PickerGroup Group { get; }
    public PickerItem Item { get; }
    public KeyModifiers KeyModifiers { get; }
}
