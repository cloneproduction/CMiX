// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Threading;
using CMiX.UI.Menus;

namespace CMiX.UI.Areas
{
    // The Area menu, with the words of Blender. An edge and the header of an area open it. It is built when it opens, so its words follow the tree.
    public static class AreaOptionsMenu
    {
        public const string Title = "Area";
        public const string SplitVerticalId = "area.split-vertical";
        public const string SplitHorizontalId = "area.split-horizontal";
        public const string JoinFirstId = "area.join-first";
        public const string JoinSecondId = "area.join-second";
        public const string SwapId = "area.swap";
        public const string MaximizeId = "area.maximize";
        public const string CloseId = "area.close";
        private const int AreasOfASplit = 2;

        // The rows of an edge. The split rows split the area under the pointer.
        public static ContextMenu BuildForEdge(PanelAreas panel, AreaSplit split, Control edge)
        {
            var tree = TreeOf(panel);
            var builder = new ContextMenuTitled(edge, () => Title, SplitVerticalId);
            AddSplitRows(builder, panel, tree, panel.AreaUnderPointer);
            builder.Line();
            builder.Action(JoinFirstId, JoinWord(split, AreaSide.First), () => Run(() => tree.JoinArea(split, AreaSide.First)));
            builder.Action(JoinSecondId, JoinWord(split, AreaSide.Second), () => Run(() => tree.JoinArea(split, AreaSide.Second)));
            builder.Action(SwapId, "Swap Areas", () => Run(() => tree.SwapAreas(split)));
            return builder.Build();
        }

        // The rows of one area. The split rows split this area.
        public static ContextMenu BuildForArea(PanelAreas panel, AreaLeaf area, Control source)
        {
            var tree = TreeOf(panel);
            var builder = new ContextMenuTitled(source, () => Title, SplitVerticalId);
            AddSplitRows(builder, panel, tree, area);
            builder.Line();
            var maximize = builder.Action(MaximizeId, "Toggle Maximize Area", () => Run(() => ToggleMaximize(tree, area)));
            maximize.InputGesture = panel.MaximizeGesture;
            var close = builder.Action(CloseId, "Close Area", () => Run(() => Close(tree, area)));
            close.IsEnabled = tree.ParentOf(area) != null;
            return builder.Build();
        }

        private static AreaTree TreeOf(PanelAreas panel)
        {
            if (panel.Tree == null)
            {
                throw new InvalidOperationException("The panel shows no tree.");
            }

            return panel.Tree;
        }

        // A Vertical Split makes a vertical edge: the two areas stack side by side.
        private static void AddSplitRows(ContextMenuTitled builder, PanelAreas panel, AreaTree tree, AreaLeaf? target)
        {
            var splitVertical = builder.Action(SplitVerticalId, "Vertical Split", () => Run(() => tree.SplitArea(target!, SplitDirection.Horizontal)));
            splitVertical.IsEnabled = CanSplit(panel, target, SplitDirection.Horizontal);
            var splitHorizontal = builder.Action(SplitHorizontalId, "Horizontal Split", () => Run(() => tree.SplitArea(target!, SplitDirection.Vertical)));
            splitHorizontal.IsEnabled = CanSplit(panel, target, SplitDirection.Vertical);
        }

        private static void ToggleMaximize(AreaTree tree, AreaLeaf area)
        {
            if (tree.Maximized != null)
            {
                tree.RestoreAreas();
            }
            else
            {
                tree.MaximizeArea(area);
            }
        }

        // The parent split of the area joins and keeps the other area.
        private static void Close(AreaTree tree, AreaLeaf area)
        {
            var parent = tree.ParentOf(area);
            if (parent == null)
            {
                return;
            }

            var keep = AreaSide.First;
            if (parent.First == area)
            {
                keep = AreaSide.Second;
            }

            tree.JoinArea(parent, keep);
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
