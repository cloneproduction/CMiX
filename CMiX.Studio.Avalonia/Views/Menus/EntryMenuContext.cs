// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Prefabs;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Texts;

namespace CMiX.Studio.Avalonia.Views.Menus
{
    // What an entry of the entry menu acts on: the item in its list, the name box that Rename edits and the card of the menu.
    public sealed record EntryMenuContext(TargetPlace? Place, TextBoxEditable? NameBox, Card? Card);
}
