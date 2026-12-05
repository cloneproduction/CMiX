// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tree.Entries
{
    // The keys that are down when an entry is pressed.
    public sealed record TreeEntryPressKeys(bool IsControlDown, bool IsShiftDown);
}
