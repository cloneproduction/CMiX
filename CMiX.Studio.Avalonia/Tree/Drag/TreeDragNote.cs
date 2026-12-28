// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Tree.Drag;

// The line under the tree during a drag: where the entry goes and what the grey entries mean.
public static class TreeDragNote
{
    public static string Of(TreeDragLook look) => UiText.Format("Move into {0}. Grey entries can not take it.", NameOf(look));

    // The key is the gesture that opens the card at once.
    public static string OfNearCard(TreeDragLook look, TreeNode card, string key) =>
        UiText.Format("Move into {0}. Grey entries can not take it. {1} opens {2} now.", NameOf(look), key, card.ShownName);

    // With no near card or no key, the note is the plain note.
    public static string WithNearCard(TreeDragLook look, TreeNode? card, string? key) =>
        card is not null && key is not null ? OfNearCard(look, card, key) : Of(look);

    private static string NameOf(TreeDragLook look) => look.HolderNode?.ShownName ?? UiText.Of("the project");
}
