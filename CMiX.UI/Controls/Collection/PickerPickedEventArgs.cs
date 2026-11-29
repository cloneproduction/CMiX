// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;

namespace CMiX.UI.Controls.Collection
{
    // The row that the user picked, and its group.
    public sealed class PickerPickedEventArgs : EventArgs
    {
        public PickerPickedEventArgs(PickerGroup group, PickerItem item)
        {
            Group = group;
            Item = item;
        }

        public PickerGroup Group { get; }
        public PickerItem Item { get; }
    }
}
