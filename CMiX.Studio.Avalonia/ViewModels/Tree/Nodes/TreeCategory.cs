// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.ViewModels.Tree.Nodes
{
    // An item and its group have the same kind. A composition and a layer are both composable.
    public enum TreeCategory
    {
        Composable,
        Entity,
        Camera,
        Light,
        Texture,
        Filter,
        Modifier,
        Modulator
    }
}
