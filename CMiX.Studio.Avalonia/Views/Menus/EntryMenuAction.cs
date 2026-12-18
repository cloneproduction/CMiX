// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Studio.Avalonia.Settings.Shortcuts;

namespace CMiX.Studio.Avalonia.Views.Menus
{
    // One entry of the entry menu. The command name is the id of the entry (see MenuAnchor) and the key of its shortcut.
    public sealed record EntryMenuAction(string Command, string Icon, Action<EntryMenuContext> Run)
    {
        // The entry is greyed when it cannot run. By default it needs an item in a list.
        public Func<EntryMenuContext, bool> CanRun { get; init; } = context => context.Place != null;

        // The entry is hidden when it does not show.
        public Func<EntryMenuContext, bool> Shows { get; init; } = _ => true;

        // An entry that replaces data is never under the pointer when the menu opens.
        public bool ReplacesData { get; init; }

        public string Label { get; init; } = ShortcutCommands.LabelOf(Command);
    }
}
