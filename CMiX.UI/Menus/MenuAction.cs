// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Input;

namespace CMiX.UI.Menus
{
    // One entry of a context menu. The id is the id of the entry (see MenuAnchor). The icon is a key of MenuItemIcon, or null for no icon.
    // The menu builds its actions again at each opening, so CanRun is the state of that moment.
    public sealed record MenuAction(string Id, string Label, string? Icon, Action Run)
    {
        // The entry is greyed when it cannot run.
        public bool CanRun { get; init; } = true;

        public KeyGesture? Gesture { get; init; }

        // An entry that replaces data is never under the pointer when the menu opens.
        public bool ReplacesData { get; init; }
    }
}
