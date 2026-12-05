// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.ViewModels.Tree;

namespace CMiX.Studio.Avalonia.Tree.Move
{
    // The line under the tree during a drag: where the entry goes and what the grey entries mean.
    public static class TreeDragNote
    {
        public static string Of(TreeDragLook look) => $"Move into {NameOf(look)}. Grey entries can not take it.";

        // The key is the gesture that opens the card at once.
        public static string OfNearCard(TreeDragLook look, TreeNode card, string key) => $"{Of(look)} {key} opens {card.Header} now.";

        // With no near card or no key, the note is the plain note.
        public static string WithNearCard(TreeDragLook look, TreeNode? card, string? key) =>
            card != null && key != null ? OfNearCard(look, card, key) : Of(look);

        private static string NameOf(TreeDragLook look) => look.HolderNode?.Header ?? "the project";
    }
}
