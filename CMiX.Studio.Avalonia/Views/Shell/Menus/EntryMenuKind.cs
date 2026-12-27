// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Views.Shell.Menus;

// The menu that the entries of a list get.
public enum EntryMenuKind
{
    None,
    // A list of an owner: an entry can be moved in it and removed from it.
    Slot,
    // The list of all the items of the project: an entry has no place to move to, and it is removed from every list.
    Repository,
    // A group or a scene: it moves and is removed like a slot entry, and its menu says Delete.
    Composable,
    // The empty space of the project tree: it has no item, so every entry of its menu is greyed.
    Group
}
