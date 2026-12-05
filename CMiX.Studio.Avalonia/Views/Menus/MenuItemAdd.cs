// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Studio.Avalonia.ViewModels.Tree;

namespace CMiX.Studio.Avalonia.Views.Menus
{
    // An entry that adds one thing, at the top of the context menu of an entry of the tree (see ContextMenuPrefab).
    // The id has the prefix of the menu, such as "entry.add-composition".
    public sealed record MenuItemAdd(string Id, string Header, Action? Execute = null);
}
