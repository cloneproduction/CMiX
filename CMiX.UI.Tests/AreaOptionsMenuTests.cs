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
using CMiX.UI.Controls;
using CMiX.UI.Menus;
using CMiX.UI.Popups;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The Area menu of an edge and of an area: a right press on an edge opens it, its words follow the direction, and each row changes the tree.
    public class AreaOptionsMenuTests
    {
        private const double TreeRatio = 0.3;

        // The window is large enough that the Inspector can split in both directions, and the Tabs only side by side.
        private static AreaScreen Show()
        {
            var least = Tokens.Get<double>(PanelAreas.AreaMinSizeKey);
            var areas = new AreaScreen(TreeRatio);
            areas.Panel.LeafTemplate = new FuncDataTemplate<AreaLeaf>((leaf, _) => new Panel { Background = Brushes.Transparent });
            areas.Show(least * 6, least * 4);
            return areas;
        }

        // A right press and a release on the middle of the edge. Returns the menu of the edge.
        private static ContextMenu Open(AreaScreen areas, AreaSplit split)
        {
            var edge = areas.EdgeOf(split);
            areas.RightClick(edge);
            return Assert.IsType<ContextMenu>(areas.Panel.OpenMenuOf(edge));
        }

        private static void Click(ContextMenu menu, string id) => Click(MenuRows.ById(menu.ItemsSource!, id));

        // A left press in the middle of the host places the split of the split mode.
        private static void Place(Window window, Control host) => PointerInput.Click(window, PointerInput.CenterOf(window, host));

        [AvaloniaFact]
        public void VerticalSplit_Clicked_StartsTheSplitModeAndKeepsTheTreeUntilALeftPress()
        {
            using var areas = Show();
            areas.MoveOver(areas.Inspector);
            var root = areas.Root;

            Click(OpenArea(areas, areas.Inspector), AreaOptionsMenu.SplitVerticalId);

            Assert.Same(root, areas.Areas.Root);
            Assert.Same(areas.Inspector, areas.Inner.First);
            Assert.True(areas.Panel.SplitLine.IsVisible);

            Place(areas.Window, areas.HostOf(areas.Inspector));

            var split = Assert.IsType<AreaSplit>(areas.Inner.First);
            Assert.Equal(SplitDirection.Horizontal, split.Direction);
            Assert.Equal(0.5, split.Ratio, 0.01);
            Assert.False(areas.Panel.SplitLine.IsVisible);
        }

        [AvaloniaFact]
        public void RightPress_OnTheEdge_OpensTheMenuAndStartsNoDrag()
        {
            using var areas = Show();
            var edge = areas.EdgeOf(areas.Root);
            var start = PointerInput.CenterOf(areas.Window, edge);
            var end = new Point(start.X + Tokens.Get<double>(PanelAreas.AreaMinSizeKey) / 2, start.Y);

            areas.Window.MouseMove(start);
            Dispatcher.UIThread.RunJobs();
            areas.Window.MouseDown(start, MouseButton.Right);
            areas.Window.MouseMove(end);
            Dispatcher.UIThread.RunJobs();
            areas.Window.MouseUp(end, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();

            Assert.True(areas.Panel.OpenMenuOf(edge)!.IsOpen);
            Assert.Equal(TreeRatio, areas.Root.Ratio);
        }

        [AvaloniaFact]
        public void RightPress_OnTheEdgeWhileItsMenuIsOpen_BuildsANewMenuForTheAreaUnderThePointer()
        {
            using var areas = Show();
            var edge = areas.EdgeOf(areas.Root);
            var first = Open(areas, areas.Root);
            Assert.False(MenuRows.ById(first.ItemsSource!, AreaOptionsMenu.SplitHorizontalId).IsEnabled);
            areas.MoveOver(areas.Tree);

            var second = Open(areas, areas.Root);

            Assert.NotSame(first, second);
            Assert.True(second.IsOpen);
            Assert.False(first.IsOpen);
            Assert.Same(areas.Tree, areas.Panel.AreaUnderPointer);
            Assert.True(MenuRows.ById(second.ItemsSource!, AreaOptionsMenu.SplitHorizontalId).IsEnabled);
            Assert.Null(edge.ContextMenu);
            second.Close();
        }

        [AvaloniaFact]
        public void RightPress_OnTheEdgeThenMove_RaisesNoDragStarted()
        {
            using var areas = Show();
            var edge = areas.EdgeOf(areas.Root);
            var drags = 0;
            edge.DragStarted += (s, e) => drags++;
            var start = PointerInput.CenterOf(areas.Window, edge);
            var end = new Point(start.X + Tokens.Get<double>(PanelAreas.AreaMinSizeKey) / 2, start.Y);

            areas.Window.MouseMove(start);
            Dispatcher.UIThread.RunJobs();
            areas.Window.MouseDown(start, MouseButton.Right);
            areas.Window.MouseMove(end);
            Dispatcher.UIThread.RunJobs();
            areas.Window.MouseUp(end, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(0, drags);
        }

        [AvaloniaFact]
        public void LeftDrag_OnTheEdge_ChangesTheRatio()
        {
            using var areas = Show();
            var edge = areas.EdgeOf(areas.Root);
            var start = PointerInput.CenterOf(areas.Window, edge);
            var end = new Point(start.X + Tokens.Get<double>(PanelAreas.AreaMinSizeKey) / 2, start.Y);

            areas.Window.MouseMove(start);
            Dispatcher.UIThread.RunJobs();
            areas.Window.MouseDown(start, MouseButton.Left);
            areas.Window.MouseMove(end);
            Dispatcher.UIThread.RunJobs();
            areas.Window.MouseUp(end, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.True(areas.Root.Ratio > TreeRatio, $"The ratio is {areas.Root.Ratio}.");
            Assert.Null(areas.Panel.OpenMenuOf(edge));
        }

        [AvaloniaFact]
        public void Open_AHorizontalSplit_ShowsTheRowsWithJoinLeftAndRight()
        {
            using var areas = Show();

            var menu = Open(areas, areas.Root);
            var rows = menu.ItemsSource!.OfType<MenuItem>().ToList();

            Assert.Equal(AreaOptionsMenu.Title, PopupTitle.GetText(menu));
            Assert.Equal(new object?[] { "Vertical Split", "Horizontal Split", "-", "Join Left", "Join Right", "Swap Areas" },
                rows.Select(row => row.Header));
            Assert.Equal(new[] { "area.split-vertical", "area.split-horizontal", "area.join-first", "area.join-second", "area.swap" },
                rows.Select(MenuAnchor.GetId).OfType<string>());
            Assert.Equal("Join Left", MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.JoinFirstId).Header);
            Assert.Equal("Join Right", MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.JoinSecondId).Header);
            Assert.True(MenuAnchor.GetIsAnchor(MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.SplitVerticalId)));
        }

        private static string?[] IconKeysOf(System.Collections.IEnumerable rows) =>
            rows.OfType<MenuItem>().Where(row => MenuAnchor.GetId(row) != null).Select(row => (row.Icon as AppIcon)?.IconKey).ToArray();

        [AvaloniaFact]
        public void Open_AHorizontalSplit_GivesEveryRowItsIcon()
        {
            using var areas = Show();

            var menu = Open(areas, areas.Root);

            Assert.Equal(new string?[] { "SplitVertical", "SplitHorizontal", "JoinLeft", "JoinRight", "Swap" }, IconKeysOf(menu.ItemsSource!));
        }

        [AvaloniaFact]
        public void Open_AVerticalSplit_GivesTheJoinRowsTheUpAndDownIcons()
        {
            using var areas = Show();

            var menu = Open(areas, areas.Inner);

            Assert.Equal(new string?[] { "SplitVertical", "SplitHorizontal", "JoinUp", "JoinDown", "Swap" }, IconKeysOf(menu.ItemsSource!));
        }

        [AvaloniaFact]
        public void BuildForArea_AnArea_GivesEveryRowItsIcon()
        {
            using var areas = Show();

            var menu = OpenArea(areas, areas.Inspector);

            Assert.Equal(new string?[] { "SplitVertical", "SplitHorizontal", "Maximize", "Close" }, IconKeysOf(menu.ItemsSource!));
        }

        [AvaloniaFact]
        public void Open_AVerticalSplit_ShowsJoinUpAndDown()
        {
            using var areas = Show();

            var menu = Open(areas, areas.Inner);

            Assert.Equal("Join Up", MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.JoinFirstId).Header);
            Assert.Equal("Join Down", MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.JoinSecondId).Header);
            Assert.Equal("Swap Areas", MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.SwapId).Header);
        }

        [AvaloniaFact]
        public void Open_WithNoAreaUnderThePointer_DisablesTheSplitRows()
        {
            using var areas = Show();

            var menu = Open(areas, areas.Root);

            Assert.Null(areas.Panel.AreaUnderPointer);
            Assert.False(MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.SplitVerticalId).IsEnabled);
            Assert.False(MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.SplitHorizontalId).IsEnabled);
            Assert.True(MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.JoinFirstId).IsEnabled);
        }

        [AvaloniaFact]
        public void Open_AfterThePointerWasOverAnArea_EnablesTheSplitRows()
        {
            using var areas = Show();
            areas.MoveOver(areas.Inspector);

            var menu = Open(areas, areas.Root);

            Assert.Same(areas.Inspector, areas.Panel.AreaUnderPointer);
            Assert.True(MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.SplitVerticalId).IsEnabled);
            Assert.True(MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.SplitHorizontalId).IsEnabled);
        }

        [AvaloniaFact]
        public void Open_OverAnAreaTooLowToCut_DisablesHorizontalSplit()
        {
            using var areas = Show();
            areas.MoveOver(areas.Tabs);

            var menu = Open(areas, areas.Inner);

            Assert.True(MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.SplitVerticalId).IsEnabled);
            Assert.False(MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.SplitHorizontalId).IsEnabled);
        }

        [AvaloniaFact]
        public void VerticalSplit_Clicked_SplitsTheAreaSideBySide()
        {
            using var areas = Show();
            areas.MoveOver(areas.Inspector);

            Click(Open(areas, areas.Root), AreaOptionsMenu.SplitVerticalId);
            Place(areas.Window, areas.HostOf(areas.Inspector));

            var split = Assert.IsType<AreaSplit>(areas.Inner.First);
            Assert.Equal(SplitDirection.Horizontal, split.Direction);
            Assert.Same(areas.Inspector, split.First);
        }

        [AvaloniaFact]
        public void HorizontalSplit_Clicked_SplitsTheAreaTopToBottom()
        {
            using var areas = Show();
            areas.MoveOver(areas.Inspector);

            Click(Open(areas, areas.Root), AreaOptionsMenu.SplitHorizontalId);
            Place(areas.Window, areas.HostOf(areas.Inspector));

            var split = Assert.IsType<AreaSplit>(areas.Inner.First);
            Assert.Equal(SplitDirection.Vertical, split.Direction);
            Assert.Same(areas.Inspector, split.First);
        }

        [AvaloniaFact]
        public void JoinLeft_Clicked_KeepsTheFirstArea()
        {
            using var areas = Show();

            Click(Open(areas, areas.Root), AreaOptionsMenu.JoinFirstId);

            Assert.Same(areas.Tree, areas.Areas.Root);
        }

        [AvaloniaFact]
        public void JoinRight_Clicked_KeepsTheSecondArea()
        {
            using var areas = Show();
            var inner = areas.Inner;

            Click(Open(areas, areas.Root), AreaOptionsMenu.JoinSecondId);

            Assert.Same(inner, areas.Areas.Root);
        }

        [AvaloniaFact]
        public void JoinDown_Clicked_KeepsTheLowerArea()
        {
            using var areas = Show();

            Click(Open(areas, areas.Inner), AreaOptionsMenu.JoinSecondId);

            Assert.Same(areas.Tabs, areas.Root.Second);
        }

        [AvaloniaFact]
        public void SwapAreas_Clicked_ExchangesTheTwoAreas()
        {
            using var areas = Show();
            var inner = areas.Inner;

            Click(Open(areas, areas.Root), AreaOptionsMenu.SwapId);

            Assert.Same(inner, areas.Root.First);
            Assert.Same(areas.Tree, areas.Root.Second);
            Assert.Equal(1 - TreeRatio, areas.Root.Ratio, 0.0001);
        }

        [AvaloniaFact]
        public void SwapAreas_Clicked_KeepsTheRowUsedLastOfTheValueMenu()
        {
            using var areas = Show();
            MenuAnchor.SetLastUsed(areas.Window, "value", "value.reset");

            Click(Open(areas, areas.Root), AreaOptionsMenu.SwapId);

            Assert.Equal(AreaOptionsMenu.SwapId, MenuAnchor.GetLastUsed(areas.Window, "area"));
            Assert.Equal("value.reset", MenuAnchor.GetLastUsed(areas.Window, "value"));
        }

        [AvaloniaFact]
        public void CloseArea_Clicked_IsNotRemembered()
        {
            using var areas = Show();
            var menu = OpenArea(areas, areas.Inspector);

            Click(menu, AreaOptionsMenu.CloseId);

            Assert.Null(MenuAnchor.GetLastUsed(areas.Window, "area"));
        }

        [AvaloniaFact]
        public void Open_TheMenuOfAnEdge_MarksTheJoinRowsAsRowsThatReplaceData()
        {
            using var areas = Show();

            var menu = Open(areas, areas.Root);

            Assert.True(MenuAnchor.GetReplacesData(MenuRows.ById(menu.ItemsSource!, AreaOptionsMenu.JoinFirstId)));
            Assert.True(MenuAnchor.GetReplacesData(MenuRows.ById(menu.ItemsSource!, AreaOptionsMenu.JoinSecondId)));
            Assert.False(MenuAnchor.GetReplacesData(MenuRows.ById(menu.ItemsSource!, AreaOptionsMenu.SwapId)));
        }

        private static ContextMenu OpenArea(AreaScreen areas, AreaLeaf leaf) =>
            AreaOptionsMenu.BuildForArea(areas.Panel, leaf, areas.Panel.HostOf(leaf)!);

        [AvaloniaFact]
        public void BuildForArea_AnArea_ShowsTheRowsOfTheArea()
        {
            using var areas = Show();

            var menu = OpenArea(areas, areas.Inspector);
            var rows = menu.ItemsSource!.OfType<MenuItem>().ToList();

            Assert.Equal(AreaOptionsMenu.Title, PopupTitle.GetText(menu));
            Assert.Equal(new object?[] { "Vertical Split", "Horizontal Split", "-", "Toggle Maximize Area", "Close Area" },
                rows.Select(row => row.Header));
            Assert.Equal(new[] { "area.split-vertical", "area.split-horizontal", "area.maximize", "area.close" },
                rows.Select(MenuAnchor.GetId).OfType<string>());
        }

        [AvaloniaFact]
        public void BuildForArea_WithAMaximizeGesture_ShowsTheGestureOnTheMaximizeRow()
        {
            using var areas = Show();
            var gesture = new KeyGesture(Key.Space, KeyModifiers.Control);
            areas.Panel.MaximizeGesture = gesture;

            var menu = OpenArea(areas, areas.Inspector);

            Assert.Equal(gesture, MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.MaximizeId).InputGesture);
        }

        [AvaloniaFact]
        public void VerticalSplit_ClickedInTheAreaMenu_SplitsThatAreaAndNotTheAreaUnderThePointer()
        {
            using var areas = Show();
            areas.MoveOver(areas.Tree);

            Click(OpenArea(areas, areas.Inspector), AreaOptionsMenu.SplitVerticalId);
            Place(areas.Window, areas.HostOf(areas.Inspector));

            var split = Assert.IsType<AreaSplit>(areas.Inner.First);
            Assert.Equal(SplitDirection.Horizontal, split.Direction);
            Assert.Same(areas.Inspector, split.First);
            Assert.Same(areas.Tree, areas.Root.First);
        }

        [AvaloniaFact]
        public void HorizontalSplit_ClickedInTheAreaMenu_SplitsThatAreaTopToBottom()
        {
            using var areas = Show();
            areas.MoveOver(areas.Tree);

            Click(OpenArea(areas, areas.Inspector), AreaOptionsMenu.SplitHorizontalId);
            Place(areas.Window, areas.HostOf(areas.Inspector));

            var split = Assert.IsType<AreaSplit>(areas.Inner.First);
            Assert.Equal(SplitDirection.Vertical, split.Direction);
            Assert.Same(areas.Inspector, split.First);
        }

        [AvaloniaFact]
        public void BuildForArea_AnAreaTooLowToCut_DisablesHorizontalSplit()
        {
            using var areas = Show();

            var menu = OpenArea(areas, areas.Tabs);

            Assert.True(MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.SplitVerticalId).IsEnabled);
            Assert.False(MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.SplitHorizontalId).IsEnabled);
        }

        [AvaloniaFact]
        public void ToggleMaximizeArea_Clicked_MaximizesThatArea()
        {
            using var areas = Show();
            areas.MoveOver(areas.Tree);

            Click(OpenArea(areas, areas.Inspector), AreaOptionsMenu.MaximizeId);

            Assert.Same(areas.Inspector, areas.Areas.Maximized);
        }

        [AvaloniaFact]
        public void ToggleMaximizeArea_ClickedWhileAnAreaIsMaximized_RestoresTheAreas()
        {
            using var areas = Show();
            areas.Areas.MaximizeArea(areas.Inspector);
            Dispatcher.UIThread.RunJobs();

            Click(OpenArea(areas, areas.Inspector), AreaOptionsMenu.MaximizeId);

            Assert.Null(areas.Areas.Maximized);
        }

        [AvaloniaFact]
        public void CloseArea_Clicked_JoinsTheParentAndKeepsTheOtherArea()
        {
            using var areas = Show();
            var root = areas.Root;

            Click(OpenArea(areas, areas.Inspector), AreaOptionsMenu.CloseId);

            Assert.Same(root, areas.Areas.Root);
            Assert.Same(areas.Tabs, root.Second);
        }

        [AvaloniaFact]
        public void CloseArea_OnTheFirstArea_KeepsTheSecondArea()
        {
            using var areas = Show();
            var inner = areas.Inner;

            Click(OpenArea(areas, areas.Tree), AreaOptionsMenu.CloseId);

            Assert.Same(inner, areas.Areas.Root);
        }

        [AvaloniaFact]
        public void CloseArea_OnTheRootArea_IsDisabled()
        {
            var least = Tokens.Get<double>(PanelAreas.AreaMinSizeKey);
            var leaf = new AreaLeaf("Tree");
            var tree = new AreaTree(leaf);
            var panel = new PanelAreas { Tree = tree };
            TestWindow.Show(panel, least * 4, least * 4);
            TestWindow.Render();

            var menu = AreaOptionsMenu.BuildForArea(panel, leaf, panel.HostOf(leaf)!);

            Assert.False(MenuRows.ById(menu.ItemsSource!,AreaOptionsMenu.CloseId).IsEnabled);
        }

        [AvaloniaFact]
        public void VerticalSplit_OnASingleRootArea_SplitsIt()
        {
            var least = Tokens.Get<double>(PanelAreas.AreaMinSizeKey);
            var leaf = new AreaLeaf("Tree");
            var tree = new AreaTree(leaf);
            var panel = new PanelAreas { Tree = tree };
            var window = TestWindow.Show(panel, least * 4, least * 4);
            TestWindow.Render();

            Click(AreaOptionsMenu.BuildForArea(panel, leaf, panel.HostOf(leaf)!), AreaOptionsMenu.SplitVerticalId);
            Place(window, panel.HostOf(leaf)!);

            var split = Assert.IsType<AreaSplit>(tree.Root);
            Assert.Equal(SplitDirection.Horizontal, split.Direction);
            Assert.Same(leaf, split.First);
        }

        private static void Click(MenuItem row)
        {
            row.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void AreaRows_AnArea_ReturnsTheRowsWithTheirIds()
        {
            using var areas = Show();

            var rows = AreaOptionsMenu.AreaRows(areas.Panel, areas.Inspector);

            Assert.Equal(new object?[] { "Vertical Split", "Horizontal Split", "-", "Toggle Maximize Area", "Close Area" },
                rows.Select(row => row.Header));
            Assert.Equal(new string?[] { "area.split-vertical", "area.split-horizontal", null, "area.maximize", "area.close" },
                rows.Select(MenuAnchor.GetId));
        }

        [AvaloniaFact]
        public void AreaRows_VerticalSplitClicked_SplitsThatArea()
        {
            using var areas = Show();

            Click(MenuRows.ById(AreaOptionsMenu.AreaRows(areas.Panel, areas.Inspector), AreaOptionsMenu.SplitVerticalId));
            Place(areas.Window, areas.HostOf(areas.Inspector));

            var split = Assert.IsType<AreaSplit>(areas.Inner.First);
            Assert.Equal(SplitDirection.Horizontal, split.Direction);
            Assert.Same(areas.Inspector, split.First);
        }

        [AvaloniaFact]
        public void AreaRows_HorizontalSplitClicked_SplitsThatAreaTopToBottom()
        {
            using var areas = Show();

            Click(MenuRows.ById(AreaOptionsMenu.AreaRows(areas.Panel, areas.Inspector), AreaOptionsMenu.SplitHorizontalId));
            Place(areas.Window, areas.HostOf(areas.Inspector));

            var split = Assert.IsType<AreaSplit>(areas.Inner.First);
            Assert.Equal(SplitDirection.Vertical, split.Direction);
        }

        [AvaloniaFact]
        public void AreaRows_ToggleMaximizeClicked_MaximizesThatArea()
        {
            using var areas = Show();

            Click(MenuRows.ById(AreaOptionsMenu.AreaRows(areas.Panel, areas.Tabs), AreaOptionsMenu.MaximizeId));

            Assert.Same(areas.Tabs, areas.Areas.Maximized);
        }

        [AvaloniaFact]
        public void AreaRows_CloseClicked_KeepsTheOtherArea()
        {
            using var areas = Show();
            var root = areas.Root;

            Click(MenuRows.ById(AreaOptionsMenu.AreaRows(areas.Panel, areas.Tabs), AreaOptionsMenu.CloseId));

            Assert.Same(areas.Inspector, root.Second);
        }

        [AvaloniaFact]
        public void AreaRows_OnASingleRootArea_DisablesCloseAndSplits()
        {
            var least = Tokens.Get<double>(PanelAreas.AreaMinSizeKey);
            var leaf = new AreaLeaf("Tree");
            var tree = new AreaTree(leaf);
            var panel = new PanelAreas { Tree = tree };
            var window = TestWindow.Show(panel, least * 4, least * 4);
            TestWindow.Render();
            var rows = AreaOptionsMenu.AreaRows(panel, leaf);

            Assert.False(MenuRows.ById(rows, AreaOptionsMenu.CloseId).IsEnabled);
            Click(MenuRows.ById(rows, AreaOptionsMenu.SplitHorizontalId));
            Place(window, panel.HostOf(leaf)!);

            var split = Assert.IsType<AreaSplit>(tree.Root);
            Assert.Equal(SplitDirection.Vertical, split.Direction);
            Assert.Same(leaf, split.First);
        }
    }
}
