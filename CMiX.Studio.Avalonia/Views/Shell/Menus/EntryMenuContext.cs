// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Windows.Input;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Texts;

namespace CMiX.Studio.Avalonia.Views.Shell.Menus;

// What an entry of the entry menu acts on: the item in its list, the name box that Rename edits and the card of the menu.
public sealed record EntryMenuContext(TargetPlace? Place, TextBoxEditable? NameBox, Card? Card)
{
    // The command of the entry Group. Only the menu of the tree has it.
    public ICommand? GroupItems { get; init; }

    // The command of the entry Duplicate in the menu of the tree. Null in every other menu: the entry then copies the item of Place.
    public ICommand? DuplicateItem { get; init; }
}
