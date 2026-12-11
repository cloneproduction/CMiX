// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Menus;
using CompositionModel = CMiX.Core.Compositing.Composition;
using LayerModel = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Views.Tree.Input
{
    internal static class TreeMenuKind
    {
        // A group entry gets the inert menu, a layer or a composition the menu of a composable, every other item the menu of a slot.
        public static EntryMenuKind Of(TreeNode node) =>
            node.Item == null ? EntryMenuKind.Group
            : node.Item is CompositionModel or LayerModel ? EntryMenuKind.Composable
            : EntryMenuKind.Slot;
    }
}
