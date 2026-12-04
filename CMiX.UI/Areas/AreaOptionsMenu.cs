// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Threading;
using CMiX.UI.Menus;
using CMiX.UI.Themes;

namespace CMiX.UI.Areas
{
    // The Area menu, with the words of Blender. An edge opens it, and every area has it in its context menu. It is built when it opens, so its words follow the tree.
    public static class AreaOptionsMenu
    {
        public const string Title = "Area";
        public const string EntryId = "area";
        public const string SplitVerticalId = "area.split-vertical";
        public const string SplitHorizontalId = "area.split-horizontal";
        public const string JoinFirstId = "area.join-first";
        public const string JoinSecondId = "area.join-second";
        public const string SwapId = "area.swap";
        public const string MaximizeId = "area.maximize";
        public const string CloseId = "area.close";
        private const string MenuKey = "area";
        private const int AreasOfASplit = 2;

        // The rows of an edge. The split rows split the area under the pointer.
        internal static ContextMenu BuildForEdge(PanelAreas panel, AreaSplit split, Control edge)
        {
            var tree = TreeOf(panel);
            var builder = new ContextMenuTitled(edge, MenuKey, () => Title, SplitVerticalId);
            AddRows(builder, SplitRows(panel, panel.AreaUnderPointer));
            builder.Line();
            // A join removes an area, as Close Area does.
            MenuAnchor.SetReplacesData(builder.Action(JoinFirstId, JoinRow(JoinFirstId, tree, split, AreaSide.First)), true);
            MenuAnchor.SetReplacesData(builder.Action(JoinSecondId, JoinRow(JoinSecondId, tree, split, AreaSide.Second)), true);
            builder.Action(SwapId, Row(SwapId, "Swap Areas", "Swap", () => tree.SwapAreas(split)));
            return builder.Build();
        }

        // The Area menu of a host whose content has no menu of its own.
        internal static ContextMenu BuildForArea(PanelAreas panel, AreaLeaf area, Control owner)
        {
            var builder = new ContextMenuTitled(owner, MenuKey, () => Title, SplitVerticalId);
            AddRows(builder, AreaRows(panel, area));
            return builder.Build();
        }

        // The rows of one area, with their ids. A row with the header of a line is a line. The split rows split this area.
        internal static List<MenuItem> AreaRows(PanelAreas panel, AreaLeaf area)
        {
            var tree = TreeOf(panel);
            var rows = SplitRows(panel, area);
            rows.Add(new MenuItem { Header = ContextMenuTitled.LineHeader });
            var maximize = Row(MaximizeId, "Toggle Maximize Area", "Maximize", () => tree.ToggleMaximizeArea(area));
            maximize.InputGesture = panel.MaximizeGesture;
            rows.Add(maximize);
            var close = Row(CloseId, "Close Area", "Close", () => tree.CloseArea(area));
            close.IsEnabled = tree.CanClose(area);
            MenuAnchor.SetReplacesData(close, true);
            rows.Add(close);
            return rows;
        }

        private static void AddRows(ContextMenuTitled builder, List<MenuItem> rows)
        {
            foreach (var row in rows)
            {
                if (Equals(row.Header, ContextMenuTitled.LineHeader))
                {
                    builder.Line();
                }
                else
                {
                    builder.Action(MenuAnchor.GetId(row)!, row);
                }
            }
        }

        private static MenuItem Row(string id, string header, string iconKey, Action change)
        {
            var row = MenuItemIcon.Set(new MenuItem { Header = header }, iconKey);
            MenuAnchor.SetId(row, id);
            row.Click += (_, _) => Run(change);
            return row;
        }

        private static AreaTree TreeOf(PanelAreas panel)
        {
            if (panel.Tree == null)
            {
                throw new InvalidOperationException("The panel shows no tree.");
            }

            return panel.Tree;
        }

        // A Vertical Split makes a vertical edge: the two areas stack side by side. A split row starts the split mode, and a left press places the split.
        private static List<MenuItem> SplitRows(PanelAreas panel, AreaLeaf? target)
        {
            var least = ThemeResource.Get<double>(panel, PanelAreas.AreaMinSizeKey, 0);
            var splitVertical = Row(SplitVerticalId, "Vertical Split", "SplitVertical", () => panel.StartSplit(target!, SplitDirection.Horizontal));
            splitVertical.IsEnabled = CanSplit(panel, target, SplitDirection.Horizontal, least);
            var splitHorizontal = Row(SplitHorizontalId, "Horizontal Split", "SplitHorizontal", () => panel.StartSplit(target!, SplitDirection.Vertical));
            splitHorizontal.IsEnabled = CanSplit(panel, target, SplitDirection.Vertical, least);
            return new List<MenuItem> { splitVertical, splitHorizontal };
        }

        // The header "Join Left" has the icon key "JoinLeft".
        private static MenuItem JoinRow(string id, AreaTree tree, AreaSplit split, AreaSide keep)
        {
            var side = JoinSide(split, keep);
            return Row(id, "Join " + side, "Join" + side, () => tree.JoinArea(split, keep));
        }

        // The direction in which the kept area grows, as in Blender: the second area grows left or up over the first.
        private static string JoinSide(AreaSplit split, AreaSide keep)
        {
            if (split.Direction == SplitDirection.Horizontal)
            {
                if (keep == AreaSide.Second)
                {
                    return "Left";
                }

                return "Right";
            }

            if (keep == AreaSide.Second)
            {
                return "Up";
            }

            return "Down";
        }

        // An area can split when it is shown and each new area gets the least size of an area.
        private static bool CanSplit(PanelAreas panel, AreaLeaf? target, SplitDirection direction, double least)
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
