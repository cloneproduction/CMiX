// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Threading;
using CMiX.UI.Menus;

namespace CMiX.UI.Areas
{
    // The Area Options of one edge, with the words of Blender. It is built when it opens, so its words follow the direction of the split.
    public static class AreaOptionsMenu
    {
        public const string Title = "Area";
        public const string SplitVerticalId = "area.split-vertical";
        public const string SplitHorizontalId = "area.split-horizontal";
        public const string JoinFirstId = "area.join-first";
        public const string JoinSecondId = "area.join-second";
        public const string SwapId = "area.swap";
        private const int AreasOfASplit = 2;

        public static ContextMenu Build(PanelAreas panel, AreaTree tree, AreaSplit split, Control edge)
        {
            var target = panel.AreaUnderPointer;
            var builder = new ContextMenuTitled(edge, () => Title, SplitVerticalId);

            // A Vertical Split makes a vertical edge: the two areas stack side by side.
            var splitVertical = builder.Action(SplitVerticalId, "Vertical Split", () => Run(() => tree.SplitArea(target!, SplitDirection.Horizontal)));
            splitVertical.IsEnabled = CanSplit(panel, target, SplitDirection.Horizontal);
            var splitHorizontal = builder.Action(SplitHorizontalId, "Horizontal Split", () => Run(() => tree.SplitArea(target!, SplitDirection.Vertical)));
            splitHorizontal.IsEnabled = CanSplit(panel, target, SplitDirection.Vertical);
            builder.Line();
            builder.Action(JoinFirstId, JoinWord(split, AreaSide.First), () => Run(() => tree.JoinArea(split, AreaSide.First)));
            builder.Action(JoinSecondId, JoinWord(split, AreaSide.Second), () => Run(() => tree.JoinArea(split, AreaSide.Second)));
            builder.Action(SwapId, "Swap Areas", () => Run(() => tree.SwapAreas(split)));
            return builder.Build();
        }

        // The side that a join keeps grows over the other side.
        private static string JoinWord(AreaSplit split, AreaSide keep)
        {
            if (split.Direction == SplitDirection.Horizontal)
            {
                if (keep == AreaSide.First)
                {
                    return "Join Left";
                }

                return "Join Right";
            }

            if (keep == AreaSide.First)
            {
                return "Join Up";
            }

            return "Join Down";
        }

        // An area can split when it is shown and each new area gets the least size of an area.
        private static bool CanSplit(PanelAreas panel, AreaLeaf? target, SplitDirection direction)
        {
            if (target == null)
            {
                return false;
            }

            var host = panel.HostOf(target);
            if (host == null)
            {
                return false;
            }

            var least = 0.0;
            if (panel.TryFindResource(PanelAreas.AreaMinSizeKey, out var value) && value is double size)
            {
                least = size;
            }

            var length = host.Bounds.Height;
            if (direction == SplitDirection.Horizontal)
            {
                length = host.Bounds.Width;
            }

            return length >= AreasOfASplit * least;
        }

        // Posted so the menu closes before the tree changes.
        private static void Run(Action change) => Dispatcher.UIThread.Post(change);
    }
}
