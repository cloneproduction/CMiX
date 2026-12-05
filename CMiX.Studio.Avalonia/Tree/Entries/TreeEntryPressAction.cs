// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tree.Entries
{
    // What a left press on an entry does. AddOrRemove adds the entry to the selection or takes it out. Stop ends the press with no action, PassOn lets the entry control have it.
    public enum TreeEntryPressAction
    {
        Select,
        AddOrRemove,
        SelectRange,
        PassOn,
        Stop
    }
}
