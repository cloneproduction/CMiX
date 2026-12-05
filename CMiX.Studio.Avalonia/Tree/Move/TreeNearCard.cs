// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.ViewModels.Tree;

namespace CMiX.Studio.Avalonia.Tree.Move
{
    // The closed card next to the landing place, read from the layout of the candidate, because the entries on the screen still slide.
    public static class TreeNearCard
    {
        // Null when no closed card that can take the entry is less than one entry height from the dragged entry.
        public static TreeNode? Of(TreeDragLook look, TreePress press, TreePoint pointer)
        {
            var center = pointer.Y - press.GrabOffsetY + look.Candidate.Place.EntryHeight / 2;
            TreeNode? near = null;
            var nearest = look.Candidate.Place.EntryHeight;
            foreach (var entry in look.Entries)
            {
                if (!IsClosedCardWithATarget(look, entry) || look.Layout.PlaceOf(entry.Key) is not { } place)
                    continue;

                var distance = Math.Abs(place.Y + place.EntryHeight / 2 - center);
                if (distance < nearest)
                {
                    nearest = distance;
                    near = entry.Node;
                }
            }

            return near;
        }

        // A key puts the dragged entry at the place of the candidate, with no pointer.
        public static TreeNode? OfKey(TreeDragLook look, TreePress press) =>
            Of(look, press, new TreePoint(press.Pointer.X, look.Candidate.Place.Y + press.GrabOffsetY));

        private static bool IsClosedCardWithATarget(TreeDragLook look, TreeEntry entry) =>
            !entry.IsExpanded && entry.Children.Count > 0 && !entry.Key.Equals(look.Dragged) && entry.Node is { HasDropTargetBelow: true };
    }
}
