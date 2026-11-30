// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Areas;
using CMiX.UI.Menus;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The Area Options of an edge: a right press opens them, their words follow the direction, and each row changes the tree.
    public class AreaOptionsMenuTests
    {
        private const double TreeRatio = 0.3;
        private const double InnerRatio = 0.6;

        private sealed class ThreeAreas
        {
            public AreaLeaf Tree { get; } = new("Tree");
            public AreaLeaf Inspector { get; } = new("Inspector");
            public AreaLeaf Tabs { get; } = new("Tabs");
            public AreaTree Areas { get; }
            public PanelAreas Panel { get; } = new();
            public Window Window { get; set; } = null!;

            public ThreeAreas()
            {
                Areas = new AreaTree(new AreaSplit(SplitDirection.Horizontal, TreeRatio, Tree,
                    new AreaSplit(SplitDirection.Vertical, InnerRatio, Inspector, Tabs)));
            }

            public AreaSplit Root => (AreaSplit)Areas.Root;

            public AreaSplit Inner => (AreaSplit)Root.Second;
        }

        // The window is large enough that the Inspector can split in both directions, and the Tabs only side by side.
        private static ThreeAreas Show()
        {
            var least = Tokens.Get<double>(PanelAreas.AreaMinSizeKey);
            var areas = new ThreeAreas();
            areas.Panel.LeafTemplate = new FuncDataTemplate<AreaLeaf>((leaf, _) => new Panel { Background = Brushes.Transparent });
            areas.Panel.Tree = areas.Areas;
            areas.Window = TestWindow.Show(areas.Panel, least * 6, least * 4);
            TestWindow.Render();
            return areas;
        }

        private static void Settle()
        {
            Dispatcher.UIThread.RunJobs();
        }

        private static Point CenterOf(ThreeAreas areas, Control control) =>
            control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), areas.Window)!.Value;

        private static void MoveOver(ThreeAreas areas, AreaLeaf leaf)
        {
            areas.Window.MouseMove(CenterOf(areas, areas.Panel.HostOf(leaf)!));
            Settle();
        }

        private static GridSplitter Edge(ThreeAreas areas, AreaSplit split) => Assert.IsType<GridSplitter>(areas.Panel.EdgeOf(split));

        // A right press and a release on the middle of the edge. Returns the menu of the edge.
        private static ContextMenu Open(ThreeAreas areas, AreaSplit split)
        {
            var edge = Edge(areas, split);
            var center = CenterOf(areas, edge);
            areas.Window.MouseMove(center);
            Settle();
            areas.Window.MouseDown(center, MouseButton.Right);
            Settle();
            areas.Window.MouseUp(center, MouseButton.Right);
            Settle();
            return Assert.IsType<ContextMenu>(edge.ContextMenu);
        }

        private static MenuItem Row(ContextMenu menu, string id) =>
            menu.ItemsSource!.OfType<MenuItem>().Single(row => MenuAnchor.GetId(row) == id);

        private static void Click(ContextMenu menu, string id)
        {
            Row(menu, id).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Settle();
        }

        [AvaloniaFact]
        public void RightPress_OnTheEdge_OpensTheMenuAndStartsNoDrag()
        {
            var areas = Show();
            var edge = Edge(areas, areas.Root);
            var start = CenterOf(areas, edge);
            var end = new Point(start.X + Tokens.Get<double>(PanelAreas.AreaMinSizeKey) / 2, start.Y);

            areas.Window.MouseMove(start);
            Settle();
            areas.Window.MouseDown(start, MouseButton.Right);
            areas.Window.MouseMove(end);
            Settle();
            areas.Window.MouseUp(end, MouseButton.Right);
            Settle();

            Assert.True(edge.ContextMenu!.IsOpen);
            Assert.Equal(TreeRatio, areas.Root.Ratio);
        }

        [AvaloniaFact]
        public void LeftDrag_OnTheEdge_ChangesTheRatio()
        {
            var areas = Show();
            var edge = Edge(areas, areas.Root);
            var start = CenterOf(areas, edge);
            var end = new Point(start.X + Tokens.Get<double>(PanelAreas.AreaMinSizeKey) / 2, start.Y);

            areas.Window.MouseMove(start);
            Settle();
            areas.Window.MouseDown(start, MouseButton.Left);
            areas.Window.MouseMove(end);
            Settle();
            areas.Window.MouseUp(end, MouseButton.Left);
            Settle();

            Assert.True(areas.Root.Ratio > TreeRatio, $"The ratio is {areas.Root.Ratio}.");
            Assert.Null(edge.ContextMenu);
        }

        [AvaloniaFact]
        public void Open_AHorizontalSplit_ShowsTheRowsWithJoinLeftAndRight()
        {
            var areas = Show();

            var menu = Open(areas, areas.Root);
            var rows = menu.ItemsSource!.OfType<MenuItem>().ToList();

            Assert.Equal(new object?[] { AreaOptionsMenu.Title, "-", "Vertical Split", "Horizontal Split", "-", "Join Left", "Join Right", "Swap Areas" },
                rows.Select(row => row.Header));
            Assert.Equal(new[] { "area.split-vertical", "area.split-horizontal", "area.join-first", "area.join-second", "area.swap" },
                rows.Select(MenuAnchor.GetId).OfType<string>());
            Assert.Equal("Join Left", Row(menu, AreaOptionsMenu.JoinFirstId).Header);
            Assert.Equal("Join Right", Row(menu, AreaOptionsMenu.JoinSecondId).Header);
            Assert.True(MenuAnchor.GetIsAnchor(Row(menu, AreaOptionsMenu.SplitVerticalId)));
        }

        [AvaloniaFact]
        public void Open_AVerticalSplit_ShowsJoinUpAndDown()
        {
            var areas = Show();

            var menu = Open(areas, areas.Inner);

            Assert.Equal("Join Up", Row(menu, AreaOptionsMenu.JoinFirstId).Header);
            Assert.Equal("Join Down", Row(menu, AreaOptionsMenu.JoinSecondId).Header);
            Assert.Equal("Swap Areas", Row(menu, AreaOptionsMenu.SwapId).Header);
        }

        [AvaloniaFact]
        public void Open_WithNoAreaUnderThePointer_DisablesTheSplitRows()
        {
            var areas = Show();

            var menu = Open(areas, areas.Root);

            Assert.Null(areas.Panel.AreaUnderPointer);
            Assert.False(Row(menu, AreaOptionsMenu.SplitVerticalId).IsEnabled);
            Assert.False(Row(menu, AreaOptionsMenu.SplitHorizontalId).IsEnabled);
            Assert.True(Row(menu, AreaOptionsMenu.JoinFirstId).IsEnabled);
        }

        [AvaloniaFact]
        public void Open_AfterThePointerWasOverAnArea_EnablesTheSplitRows()
        {
            var areas = Show();
            MoveOver(areas, areas.Inspector);

            var menu = Open(areas, areas.Root);

            Assert.Same(areas.Inspector, areas.Panel.AreaUnderPointer);
            Assert.True(Row(menu, AreaOptionsMenu.SplitVerticalId).IsEnabled);
            Assert.True(Row(menu, AreaOptionsMenu.SplitHorizontalId).IsEnabled);
        }

        [AvaloniaFact]
        public void Open_OverAnAreaTooLowToCut_DisablesHorizontalSplit()
        {
            var areas = Show();
            MoveOver(areas, areas.Tabs);

            var menu = Open(areas, areas.Inner);

            Assert.True(Row(menu, AreaOptionsMenu.SplitVerticalId).IsEnabled);
            Assert.False(Row(menu, AreaOptionsMenu.SplitHorizontalId).IsEnabled);
        }

        [AvaloniaFact]
        public void VerticalSplit_Clicked_SplitsTheAreaSideBySide()
        {
            var areas = Show();
            MoveOver(areas, areas.Inspector);

            Click(Open(areas, areas.Root), AreaOptionsMenu.SplitVerticalId);

            var split = Assert.IsType<AreaSplit>(areas.Inner.First);
            Assert.Equal(SplitDirection.Horizontal, split.Direction);
            Assert.Same(areas.Inspector, split.First);
        }

        [AvaloniaFact]
        public void HorizontalSplit_Clicked_SplitsTheAreaTopToBottom()
        {
            var areas = Show();
            MoveOver(areas, areas.Inspector);

            Click(Open(areas, areas.Root), AreaOptionsMenu.SplitHorizontalId);

            var split = Assert.IsType<AreaSplit>(areas.Inner.First);
            Assert.Equal(SplitDirection.Vertical, split.Direction);
            Assert.Same(areas.Inspector, split.First);
        }

        [AvaloniaFact]
        public void JoinLeft_Clicked_KeepsTheFirstArea()
        {
            var areas = Show();

            Click(Open(areas, areas.Root), AreaOptionsMenu.JoinFirstId);

            Assert.Same(areas.Tree, areas.Areas.Root);
        }

        [AvaloniaFact]
        public void JoinRight_Clicked_KeepsTheSecondArea()
        {
            var areas = Show();
            var inner = areas.Inner;

            Click(Open(areas, areas.Root), AreaOptionsMenu.JoinSecondId);

            Assert.Same(inner, areas.Areas.Root);
        }

        [AvaloniaFact]
        public void JoinDown_Clicked_KeepsTheLowerArea()
        {
            var areas = Show();

            Click(Open(areas, areas.Inner), AreaOptionsMenu.JoinSecondId);

            Assert.Same(areas.Tabs, areas.Root.Second);
        }

        [AvaloniaFact]
        public void SwapAreas_Clicked_ExchangesTheTwoAreas()
        {
            var areas = Show();
            var inner = areas.Inner;

            Click(Open(areas, areas.Root), AreaOptionsMenu.SwapId);

            Assert.Same(inner, areas.Root.First);
            Assert.Same(areas.Tree, areas.Root.Second);
            Assert.Equal(1 - TreeRatio, areas.Root.Ratio, 0.0001);
        }
    }
}
