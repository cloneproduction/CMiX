// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tree.Drag;

// The scene that a drop makes, as its entry shows it during the drag: the name and the colour of a scene, open, with no node.
public sealed record TreeNewScene(string Header, int ComposableDepth, int KindDepth)
{
    public bool IsExpanded => true;

    public static TreeNewScene Under(TreeNode? holder, string header) =>
        new(header, TreeNode.ComposableDepthUnder(holder, null), TreeNode.KindDepthUnder(holder, TreeCategory.Composable));
}
