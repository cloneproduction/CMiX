// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Placement;
using CMiX.UI.VisualTree;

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

        // A right click on the host opens the Area menu of the area. A menu of a control inside the host gets the Area entry.
        internal static void AttachToHost(PanelAreas panel, AreaLeaf leaf, Border host)
        {
            host.AddHandler(Control.ContextRequestedEvent, (s, e) => OpenOnRequest(panel, host, e, () => BuildForArea(panel, leaf, host)));
            host.AddHandler(ContextMenuTitled.EntriesRequestedEvent, (s, e) => AddAreaEntry(panel, host, leaf, e));
        }

        // A right click on the edge opens the Area menu of the edge.
        internal static void AttachToEdge(PanelAreas panel, AreaSplit split, GridSplitterEdge edge) =>
            edge.AddHandler(Control.ContextRequestedEvent, (s, e) => OpenOnRequest(panel, edge, e, () => BuildForEdge(panel, split, edge)));

        // A right click that no content handles opens the Area menu of the owner. A text box and a popup keep their right click.
        private static void OpenOnRequest(PanelAreas panel, Control owner, ContextRequestedEventArgs e, Func<ContextMenu> buildMenu)
        {
            if (panel.Tree == null)
            {
                return;
            }

            if (ContextMenuGuard.FromPopup(owner, e) || FromTextBox(owner, e))
            {
                return;
            }

            panel.OpenMenu(owner, buildMenu(), CursorPoint.Of(e, owner, owner));
            e.Handled = true;
        }

        // A right click in a text box is the cancel of its edit, so the text box keeps it.
        private static bool FromTextBox(Control host, ContextRequestedEventArgs e) =>
            e.Source is Visual source && TextBoxAncestor.IsInside(source, host);

        // A menu of a control inside the area gets, each time it opens, a line and the Area entry with the entries of the area.
        // The Area menu of the host has these entries already.
        private static void AddAreaEntry(PanelAreas panel, Border host, AreaLeaf leaf, MenuEntriesRequestedEventArgs e)
        {
            if (panel.Tree == null || e.Source == host)
            {
                return;
            }

            e.AddLine();
            var entry = new MenuItem { Header = Title, ItemsSource = AreaEntries(panel, leaf) };
            MenuAnchor.SetId(entry, EntryId);
            e.Add(entry);
            e.Handled = true;
        }

        // The entries of an edge. The split entries split the area under the pointer.
        internal static ContextMenu BuildForEdge(PanelAreas panel, AreaSplit split, Control edge)
        {
            var tree = TreeOf(panel);
            var builder = new ContextMenuTitled(edge, MenuKey, () => Title, SplitVerticalId);
            AddEntries(builder, SplitEntries(panel, panel.AreaUnderPointer));
            builder.Line();
            // A join removes an area, as Close Area does.
            MenuAnchor.SetReplacesData(builder.Action(JoinFirstId, JoinEntry(JoinFirstId, tree, split, AreaSide.First)), true);
            MenuAnchor.SetReplacesData(builder.Action(JoinSecondId, JoinEntry(JoinSecondId, tree, split, AreaSide.Second)), true);
            builder.Action(SwapId, Entry(SwapId, "Swap Areas", "Swap", () => tree.SwapAreas(split)));
            return builder.Build();
        }

        // The Area menu of a host whose content has no menu of its own.
        internal static ContextMenu BuildForArea(PanelAreas panel, AreaLeaf area, Control owner)
        {
            var builder = new ContextMenuTitled(owner, MenuKey, () => Title, SplitVerticalId);
            AddEntries(builder, AreaEntries(panel, area));
            return builder.Build();
        }

        // The entries of one area, with their ids. An entry with the header of a line is a line. The split entries split this area.
        internal static List<MenuItem> AreaEntries(PanelAreas panel, AreaLeaf area)
        {
            var tree = TreeOf(panel);
            var entries = SplitEntries(panel, area);
            entries.Add(new MenuItem { Header = ContextMenuTitled.LineHeader });
            var maximize = Entry(MaximizeId, "Toggle Maximize Area", "Maximize", () => tree.ToggleMaximizeArea(area));
            maximize.InputGesture = panel.MaximizeGesture;
            entries.Add(maximize);
            var close = Entry(CloseId, "Close Area", "Close", () => tree.CloseArea(area));
            close.IsEnabled = tree.CanClose(area);
            MenuAnchor.SetReplacesData(close, true);
            entries.Add(close);
            return entries;
        }

        private static void AddEntries(ContextMenuTitled builder, List<MenuItem> entries)
        {
            foreach (var entry in entries)
            {
                if (Equals(entry.Header, ContextMenuTitled.LineHeader))
                {
                    builder.Line();
                }
                else
                {
                    builder.Action(MenuAnchor.GetId(entry)!, entry);
                }
            }
        }

        private static MenuItem Entry(string id, string header, string iconKey, Action change)
        {
            var entry = MenuItemIcon.Set(new MenuItem { Header = header }, iconKey);
            MenuAnchor.SetId(entry, id);
            entry.Click += (_, _) => Run(change);
            return entry;
        }

        private static AreaTree TreeOf(PanelAreas panel)
        {
            if (panel.Tree == null)
            {
                throw new InvalidOperationException("The panel shows no tree.");
            }

            return panel.Tree;
        }

        // A Vertical Split makes a vertical edge: the two areas stack side by side. A split entry starts the split mode, and a left press places the split.
        private static List<MenuItem> SplitEntries(PanelAreas panel, AreaLeaf? target)
        {
            var canSplit = CanSplit(panel, target);
            var splitVertical = Entry(SplitVerticalId, "Vertical Split", "SplitVertical", () => panel.StartSplit(target!, SplitDirection.Horizontal));
            splitVertical.IsEnabled = canSplit;
            var splitHorizontal = Entry(SplitHorizontalId, "Horizontal Split", "SplitHorizontal", () => panel.StartSplit(target!, SplitDirection.Vertical));
            splitHorizontal.IsEnabled = canSplit;
            return new List<MenuItem> { splitVertical, splitHorizontal };
        }

        // The header "Join Left" has the icon key "JoinLeft".
        private static MenuItem JoinEntry(string id, AreaTree tree, AreaSplit split, AreaSide keep)
        {
            var side = JoinSide(split, keep);
            return Entry(id, "Join " + side, "Join" + side, () => tree.JoinArea(split, keep));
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
        // Only an area with a host in the panel can split.
        private static bool CanSplit(PanelAreas panel, AreaLeaf? target) => target != null && panel.HostOf(target) != null;

        // Posted so the menu closes before the tree changes.
        private static void Run(Action change) => Dispatcher.UIThread.Post(change);
    }
}
