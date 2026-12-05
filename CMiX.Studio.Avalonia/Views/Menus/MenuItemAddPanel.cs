// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.UI.Menus;

namespace CMiX.Studio.Avalonia.Views.Menus
{
    // The Add entry of a context menu. It opens the Add panel beside the menu with the groups of Groups. One panel serves many menus.
    // Primary is true when the menu opens on the Add entry (see MenuAnchor), false when the entry is more often duplicated or renamed.
    public sealed record MenuItemAddPanel(PanelAdd Panel, Func<IReadOnlyList<TreeAddGroup>> Groups, bool Primary);
}
