// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Threading;
using CMiX.UI.Menus;
using CMiX.UI.Areas.Tree;

namespace CMiX.UI.Areas.Menus
{
    // The Area menu, with the words of Blender. An edge opens it, and every area has it in its context menu. It is built when it opens, so its words follow the tree.
    internal static class MenuArea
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

        // The entries of one area.
        internal static List<MenuItem> AreaEntries(PanelAreas panel, AreaLeaf area)
        {
            var tree = panel.Tree!;
            var maximize = Entry(MaximizeId, "Toggle Maximize Area", "Maximize", () => tree.ToggleMaximizeArea(area));
            maximize.InputGesture = panel.MaximizeGesture;
            var close = EntryThatRemoves(CloseId, "Close Area", "Close", () => tree.CloseArea(area));
            close.IsEnabled = tree.CanClose(area);
            return new List<MenuItem>
            {
                SplitEntry(panel, area, SplitVerticalId, "Vertical", SplitDirection.Horizontal),
                SplitEntry(panel, area, SplitHorizontalId, "Horizontal", SplitDirection.Vertical),
                Line(),
                maximize,
                close,
            };
        }

        // The entries of an edge. The split entries split the area under the pointer. A join grows the kept area in the direction of its word.
        internal static List<MenuItem> EdgeEntries(PanelAreas panel, AreaSplit split)
        {
            var tree = panel.Tree!;
            var growFirst = "Down";
            var growSecond = "Up";
            if (split.Direction == SplitDirection.Horizontal)
            {
                growFirst = "Right";
                growSecond = "Left";
            }

            return new List<MenuItem>
            {
                SplitEntry(panel, panel.AreaUnderPointer, SplitVerticalId, "Vertical", SplitDirection.Horizontal),
                SplitEntry(panel, panel.AreaUnderPointer, SplitHorizontalId, "Horizontal", SplitDirection.Vertical),
                Line(),
                EntryThatRemoves(JoinFirstId, "Join " + growFirst, "Join" + growFirst, () => tree.JoinArea(split, AreaSide.First)),
                EntryThatRemoves(JoinSecondId, "Join " + growSecond, "Join" + growSecond, () => tree.JoinArea(split, AreaSide.Second)),
                Entry(SwapId, "Swap Areas", "Swap", () => tree.SwapAreas(split)),
            };
        }

        internal static ContextMenu Build(Control owner, List<MenuItem> entries)
        {
            var menu = new ContextMenuTitled(owner, "area", () => Title, SplitVerticalId);
            menu.Add(entries);
            return menu.Build();
        }

        // A Vertical Split makes a vertical edge. The entry starts the split mode, and a left press places the split.
        private static MenuItem SplitEntry(PanelAreas panel, AreaLeaf? area, string id, string word, SplitDirection direction)
        {
            var entry = Entry(id, word + " Split", "Split" + word, () => panel.StartSplit(area!, direction));
            entry.IsEnabled = area != null;
            return entry;
        }

        private static MenuItem EntryThatRemoves(string id, string header, string iconKey, Action change)
        {
            var entry = Entry(id, header, iconKey, change);
            MenuAnchor.SetReplacesData(entry, true);
            return entry;
        }

        // Posted so the menu closes before the tree changes.
        private static MenuItem Entry(string id, string header, string iconKey, Action change)
        {
            var entry = MenuItemIcon.Set(new MenuItem { Header = header }, iconKey);
            MenuAnchor.SetId(entry, id);
            entry.Click += (_, _) => Dispatcher.UIThread.Post(change);
            return entry;
        }

        private static MenuItem Line() => new() { Header = ContextMenuTitled.LineHeader };
    }
}
