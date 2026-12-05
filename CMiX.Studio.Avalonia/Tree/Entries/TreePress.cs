// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later


using CMiX.Studio.Avalonia.Tree.Layout;

namespace CMiX.Studio.Avalonia.Tree.Entries
{
    // The grab offset is the pointer y minus the top of the pressed entry. The depth is the depth of the pressed entry.
    public sealed record TreePress(TreePoint Pointer, double GrabOffsetY, int Depth)
    {
        public static TreePress At(TreePoint pointer, TreePlace place) => new(pointer, pointer.Y - place.Y, place.Depth);

        // The press of a grab is at the middle of the entry, so the entry follows the pointer to the place under it.
        public static TreePress AtMiddleOf(TreePlace place, double pointerX) =>
            new(new TreePoint(pointerX, place.Y + place.EntryHeight / 2), place.EntryHeight / 2, place.Depth);
    }
}
