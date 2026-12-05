// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Areas;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The view of a tree of areas: the bounds follow the ratios, and a change of the tree keeps the hosts of the leaves that stay.
    public class PanelAreasTests
    {
        private const double WindowWidth = 900;
        private const double WindowHeight = 600;
        private const double Tolerance = 1;
        private const double LineOffset = 40;
        private const double LeastHeight = 40;

        // The edge of a split of columns keeps the gap of the column splitter of the main window.
        private static double ColumnTolerance => Tokens.SpacingSM;

        private static AreaScreen Show(double treeRatio)
        {
            var areas = new AreaScreen(treeRatio);
            areas.Show(WindowWidth, WindowHeight);
            return areas;
        }

        // The leaves have a content that the pointer can hit.
        private static AreaScreen ShowWithPointer() => ShowWithContent(() => new Panel { Background = Brushes.Transparent });

        // Each leaf shows the content that the function builds.
        private static AreaScreen ShowWithContent(Func<Control> content)
        {
            var areas = new AreaScreen(0.3);
            areas.Panel.LeafTemplate = new FuncDataTemplate<AreaLeaf>((leaf, _) => content());
            areas.Show(WindowWidth, WindowHeight);
            return areas;
        }

        // Each leaf shows a content that sets the least height of its area.
        private static AreaScreen ShowWithLeastHeight() => ShowWithContent(() =>
        {
            var content = new Panel { Background = Brushes.Transparent };
            AreaLeastHeight.SetValue(content, LeastHeight);
            return content;
        });

        [AvaloniaFact]
        public void Show_ThreeAreas_TheBoundsFollowTheRatios()
        {
            using var areas = Show(0.3);
            var width = areas.Panel.Bounds.Width;
            var height = areas.Panel.Bounds.Height;

            var tree = areas.HostOf(areas.Tree).Bounds;
            var inspector = areas.HostOf(areas.Inspector).Bounds;
            var tabs = areas.HostOf(areas.Tabs).Bounds;

            Assert.Equal(width * 0.3, tree.Width, ColumnTolerance);
            Assert.Equal(height, tree.Height, Tolerance);
            Assert.Equal(width * 0.7, inspector.Width, ColumnTolerance);
            Assert.Equal(height * 0.6, inspector.Height, Tolerance);
            Assert.Equal(width * 0.7, tabs.Width, ColumnTolerance);
            Assert.Equal(height * 0.4, tabs.Height, Tolerance);
        }

        [AvaloniaFact]
        public void Ratio_Changed_TheBoundsFollow()
        {
            using var areas = Show(0.3);
            var split = Assert.IsType<AreaSplit>(areas.Areas.Root);

            split.Ratio = 0.5;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(areas.Panel.Bounds.Width * 0.5, areas.HostOf(areas.Tree).Bounds.Width, ColumnTolerance);
        }

        [AvaloniaFact]
        public void SplitArea_ALeaf_AddsAHostAndKeepsTheOtherHosts()
        {
            using var areas = Show(0.3);
            var tree = areas.HostOf(areas.Tree);
            var inspector = areas.HostOf(areas.Inspector);
            var inspectorContent = inspector.Child;
            var tabs = areas.HostOf(areas.Tabs);

            var split = areas.Areas.SplitArea(areas.Inspector, SplitDirection.Horizontal);
            Dispatcher.UIThread.RunJobs();

            Assert.Same(tree, areas.Panel.HostOf(areas.Tree));
            Assert.Same(inspector, areas.Panel.HostOf(areas.Inspector));
            Assert.Same(inspectorContent, inspector.Child);
            Assert.Same(tabs, areas.Panel.HostOf(areas.Tabs));
            var added = Assert.IsType<Border>(areas.Panel.HostOf((AreaLeaf)split.Second));
            Assert.Equal(4, areas.Panel.GetVisualDescendants().OfType<Border>().Count(b => b.DataContext is AreaLeaf));
            Assert.NotNull(added.GetVisualRoot());
            Assert.NotNull(inspector.GetVisualRoot());
        }

        [AvaloniaFact]
        public void SplitArea_TheRoot_KeepsTheHostOfTheLeaf()
        {
            var leaf = new AreaLeaf("Tree");
            var tree = new AreaTree(leaf);
            var panel = new PanelAreas { Tree = tree };
            TestWindow.Show(panel, WindowWidth, WindowHeight);
            var host = panel.HostOf(leaf);

            tree.SplitArea(leaf, SplitDirection.Horizontal);
            Dispatcher.UIThread.RunJobs();

            Assert.Same(host, panel.HostOf(leaf));
            Assert.NotNull(host!.GetVisualRoot());
            Assert.Equal(panel.Bounds.Width / 2, host.Bounds.Width, ColumnTolerance);
        }

        [AvaloniaFact]
        public void JoinArea_ASplit_RemovesAHostAndKeepsTheOther()
        {
            using var areas = Show(0.3);
            var inspector = areas.HostOf(areas.Inspector);
            var tabs = areas.HostOf(areas.Tabs);
            var split = Assert.IsType<AreaSplit>(((AreaSplit)areas.Areas.Root).Second);

            areas.Areas.JoinArea(split, AreaSide.First);
            Dispatcher.UIThread.RunJobs();

            Assert.Null(areas.Panel.HostOf(areas.Tabs));
            Assert.Null(tabs.GetVisualRoot());
            Assert.Same(inspector, areas.Panel.HostOf(areas.Inspector));
            Assert.Equal(areas.Panel.Bounds.Height, inspector.Bounds.Height, Tolerance);
            Assert.Equal(2, areas.Panel.GetVisualDescendants().OfType<Border>().Count(b => b.DataContext is AreaLeaf));
        }

        [AvaloniaFact]
        public void JoinArea_TheRoot_ShowsTheKeptChild()
        {
            using var areas = Show(0.3);
            var tree = areas.HostOf(areas.Tree);

            areas.Areas.JoinArea((AreaSplit)areas.Areas.Root, AreaSide.First);
            Dispatcher.UIThread.RunJobs();

            Assert.Same(areas.Panel, tree.Parent);
            Assert.Null(areas.Panel.HostOf(areas.Inspector));
            Assert.Equal(areas.Panel.Bounds.Width, tree.Bounds.Width, Tolerance);
        }

        [AvaloniaFact]
        public void SwapAreas_ASplit_KeepsBothHostsAndExchangesTheirPlaces()
        {
            using var areas = Show(0.3);
            var tree = areas.HostOf(areas.Tree);
            var inspector = areas.HostOf(areas.Inspector);
            var split = (AreaSplit)areas.Areas.Root;
            var edge = areas.EdgeOf(split);

            areas.Areas.SwapAreas(split);
            Dispatcher.UIThread.RunJobs();

            Assert.Same(tree, areas.Panel.HostOf(areas.Tree));
            Assert.Same(inspector, areas.Panel.HostOf(areas.Inspector));
            Assert.Equal(areas.Panel.Bounds.Width * 0.3, tree.Bounds.Width, ColumnTolerance);
            Assert.Equal(areas.Panel.Bounds.Width * 0.7, tree.Bounds.X, ColumnTolerance);
            Assert.Equal(0, inspector.Bounds.X, Tolerance);
            Assert.Same(edge, Assert.IsType<Grid>(edge.Parent).Children.Last());
        }

        [AvaloniaFact]
        public void TreeChanges_SplitJoinSwapMaximizeAndRestore_DetachNoHost()
        {
            using var areas = Show(0.3);
            var detached = 0;
            foreach (var leaf in new[] { areas.Tree, areas.Inspector, areas.Tabs })
            {
                areas.HostOf(leaf).DetachedFromVisualTree += (s, e) => detached++;
            }

            var split = areas.Areas.SplitArea(areas.Inspector, SplitDirection.Horizontal);
            Dispatcher.UIThread.RunJobs();
            areas.Areas.JoinArea(split, AreaSide.First);
            Dispatcher.UIThread.RunJobs();
            areas.Areas.SwapAreas(areas.Root);
            Dispatcher.UIThread.RunJobs();
            areas.Areas.MaximizeArea(areas.Tabs);
            Dispatcher.UIThread.RunJobs();
            areas.Areas.RestoreAreas();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(0, detached);
        }

        [AvaloniaFact]
        public void LeafTemplate_Set_BuildsTheContentOfEachLeaf()
        {
            using var areas = new AreaScreen(0.3);
            areas.Panel.LeafTemplate = new FuncDataTemplate<AreaLeaf>((leaf, _) => new TextBox { Text = leaf.Key });
            areas.Show(WindowWidth, WindowHeight);

            var content = Assert.IsType<TextBox>(areas.HostOf(areas.Inspector).Child);
            Assert.Equal("Inspector", content.Text);
            Assert.Same(areas.Inspector, content.DataContext);
        }

        [AvaloniaFact]
        public void LeafTemplate_Null_ShowsTheKey()
        {
            using var areas = Show(0.3);

            var key = Assert.IsType<TextBlock>(areas.HostOf(areas.Tabs).Child);
            Assert.Equal("Tabs", key.Text);

            areas.Tabs.Key = "Layers";
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("Layers", key.Text);
        }

        [AvaloniaFact]
        public void PointerEntered_AHost_SetsTheAreaUnderPointer()
        {
            using var areas = ShowWithPointer();

            areas.MoveOver(areas.Inspector);

            Assert.Same(areas.Inspector, areas.Panel.AreaUnderPointer);
        }

        [AvaloniaFact]
        public void Show_ThreeAreas_EachSplitHasOneEdgeThatFollowsItsDirection()
        {
            using var areas = Show(0.3);
            var root = (AreaSplit)areas.Areas.Root;
            var columns = areas.EdgeOf(root);
            var rows = areas.EdgeOf(areas.Inner);

            Assert.Equal(2, areas.Panel.GetVisualDescendants().OfType<GridSplitter>().Count());
            foreach (var edge in new[] { columns, rows })
            {
                var grid = Assert.IsType<Grid>(edge.Parent);
                Assert.Contains(PanelAreas.EdgeClass, edge.Classes);
                Assert.Same(Tokens.Theme(typeof(GridSplitter)), edge.Theme);
                Assert.Equal(GridResizeBehavior.PreviousAndNext, edge.ResizeBehavior);
                Assert.Same(edge, grid.Children.Last());
            }

            Assert.Equal(GridResizeDirection.Columns, columns.ResizeDirection);
            Assert.Equal(1, Grid.GetColumn(columns));
            Assert.Equal(Tokens.Get<Thickness>("SplitterColumnOverlap"), columns.Margin);
            Assert.Equal(GridResizeDirection.Rows, rows.ResizeDirection);
            Assert.Equal(1, Grid.GetRow(rows));
            Assert.Equal(Tokens.Get<Thickness>("SplitterRowOverlap"), rows.Margin);
        }

        [AvaloniaFact]
        public void Show_ThreeAreas_TheEdgeTakesNoRoom()
        {
            using var areas = Show(0.3);
            var tree = areas.HostOf(areas.Tree).Bounds;
            var inspector = areas.HostOf(areas.Inspector).Bounds;
            var tabs = areas.HostOf(areas.Tabs).Bounds;
            var overlap = Tokens.Get<Thickness>("SplitterColumnOverlap");
            var gap = Tokens.Get<double>("SplitterSize") + overlap.Left + overlap.Right;

            Assert.Equal(inspector.Bottom, tabs.Y, Tolerance);
            Assert.Equal(areas.Panel.Bounds.Height, inspector.Height + tabs.Height, Tolerance);
            var right = Assert.IsType<Grid>(areas.EdgeOf(areas.Inner).Parent).Bounds;
            Assert.Equal(gap, right.X - tree.Right, Tolerance);
            Assert.True(gap <= ColumnTolerance, $"The column edge takes {gap}.");
        }

        [AvaloniaFact]
        public void Drag_TheEdge_ChangesTheRatioAndTheCellsFollow()
        {
            using var areas = ShowWithPointer();
            var window = areas.Window;
            var split = (AreaSplit)areas.Areas.Root;
            var edge = areas.EdgeOf(split);
            var tree = areas.HostOf(areas.Tree);
            var inspector = areas.HostOf(areas.Inspector);
            var cells = tree.Bounds.Width + inspector.Bounds.Width;
            var distance = WindowWidth / 8;
            var expected = (tree.Bounds.Width + distance) / cells;
            var start = PointerInput.CenterOf(window, edge);

            window.MouseMove(start);
            Dispatcher.UIThread.RunJobs();
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(new Point(start.X + distance, start.Y));
            Dispatcher.UIThread.RunJobs();
            window.MouseUp(new Point(start.X + distance, start.Y), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(expected, split.Ratio, 0.01);
            Assert.Equal(GridUnitType.Star, ((Grid)edge.Parent!).ColumnDefinitions[0].Width.GridUnitType);
            Assert.Equal(split.Ratio, ((Grid)edge.Parent!).ColumnDefinitions[0].Width.Value, 0.0001);
            Assert.Equal(cells * split.Ratio, tree.Bounds.Width, Tolerance);
            Assert.Equal(cells * (1 - split.Ratio), inspector.Bounds.Width, Tolerance);
        }

        [AvaloniaFact]
        public void Drag_TheEdgeOfAStackedSplitFarDown_StopsAtTheLeastHeightOfTheLowerArea()
        {
            using var areas = ShowWithLeastHeight();
            var window = areas.Window;
            var start = PointerInput.CenterOf(window, areas.EdgeOf(areas.Inner));
            var end = new Point(start.X, WindowHeight - 1);

            window.MouseMove(start);
            Dispatcher.UIThread.RunJobs();
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(end);
            Dispatcher.UIThread.RunJobs();
            window.MouseUp(end, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            var tabs = areas.HostOf(areas.Tabs).Bounds;
            Assert.True(tabs.Height >= LeastHeight - Tolerance, $"The Tabs are {tabs.Height} high.");
        }

        [AvaloniaFact]
        public void LeastHeight_ANestedStackedSplit_SumsTheTwoAreasAndTheEdge()
        {
            using var areas = ShowWithLeastHeight();
            var overlap = Tokens.Get<Thickness>("SplitterRowOverlap");
            var edge = Tokens.Get<double>("SplitterSize") + overlap.Top + overlap.Bottom;

            areas.Root.Direction = SplitDirection.Vertical;
            Dispatcher.UIThread.RunJobs();

            var grid = Assert.IsType<Grid>(areas.EdgeOf(areas.Root).Parent);
            Assert.Equal(LeastHeight, grid.RowDefinitions[0].MinHeight, Tolerance);
            Assert.Equal(2 * LeastHeight + edge, grid.RowDefinitions[2].MinHeight, Tolerance);
        }

        [AvaloniaFact]
        public void LeastHeight_ASideBySideSplit_SetsNoMinHeight()
        {
            using var areas = ShowWithLeastHeight();

            areas.Inner.Direction = SplitDirection.Horizontal;
            Dispatcher.UIThread.RunJobs();

            foreach (var split in new[] { areas.Root, areas.Inner })
            {
                var grid = Assert.IsType<Grid>(areas.EdgeOf(split).Parent);
                Assert.Empty(grid.RowDefinitions);
                Assert.Equal(0, grid.MinHeight);
            }

            Assert.Equal(areas.Panel.Bounds.Height, areas.HostOf(areas.Tabs).Bounds.Height, Tolerance);
        }

        [AvaloniaFact]
        public void Direction_Changed_TurnsTheEdge()
        {
            using var areas = Show(0.3);
            var inner = areas.Inner;
            var edge = areas.EdgeOf(inner);
            var grid = Assert.IsType<Grid>(edge.Parent);

            inner.Direction = SplitDirection.Horizontal;
            Dispatcher.UIThread.RunJobs();

            Assert.Same(edge, areas.Panel.EdgeOf(inner));
            Assert.Equal(GridResizeDirection.Columns, edge.ResizeDirection);
            Assert.Equal(1, Grid.GetColumn(edge));
            Assert.Equal(0, Grid.GetRow(edge));
            Assert.Equal(Tokens.Get<double>("SplitterSize"), edge.Width);
            Assert.True(double.IsNaN(edge.Height), $"The edge is {edge.Height} high.");
            Assert.Equal(Tokens.Get<Thickness>("SplitterColumnOverlap"), edge.Margin);
            Assert.Equal(3, grid.ColumnDefinitions.Count);
            Assert.Empty(grid.RowDefinitions);
            Assert.Equal(grid.Bounds.Height, edge.Bounds.Height, Tolerance);
            Assert.True(areas.HostOf(areas.Tabs).Bounds.X > areas.HostOf(areas.Inspector).Bounds.X);
        }

        [AvaloniaFact]
        public void MaximizeArea_ALeaf_ShowsOnlyItsHostWithTheBoundsOfTheControl()
        {
            using var areas = Show(0.3);
            var inspector = areas.HostOf(areas.Inspector);
            var content = inspector.Child;

            areas.Areas.MaximizeArea(areas.Inspector);
            Dispatcher.UIThread.RunJobs();

            Assert.Same(inspector, areas.Panel.HostOf(areas.Inspector));
            Assert.True(inspector.IsVisible);
            Assert.Same(content, inspector.Child);
            Assert.Equal(areas.Panel.Bounds.Width, inspector.Bounds.Width, Tolerance);
            Assert.Equal(areas.Panel.Bounds.Height, inspector.Bounds.Height, Tolerance);
            Assert.False(areas.HostOf(areas.Tree).IsVisible);
            Assert.False(areas.HostOf(areas.Tabs).IsVisible);
            Assert.Single(areas.Panel.GetVisualDescendants().OfType<Border>(), b => b.DataContext is AreaLeaf && b.IsVisible);
            Assert.DoesNotContain(areas.Panel.GetVisualDescendants().OfType<GridSplitter>(), edge => edge.IsEffectivelyVisible);
        }

        [AvaloniaFact]
        public void RestoreAreas_AfterAMaximize_ShowsTheSameHostsWithTheSameBounds()
        {
            using var areas = Show(0.3);
            var leaves = new[] { areas.Tree, areas.Inspector, areas.Tabs };
            var hosts = leaves.Select(leaf => areas.HostOf(leaf)).ToList();
            var bounds = hosts.Select(host => host.Bounds).ToList();

            areas.Areas.MaximizeArea(areas.Inspector);
            Dispatcher.UIThread.RunJobs();
            areas.Areas.RestoreAreas();
            Dispatcher.UIThread.RunJobs();

            for (var i = 0; i < leaves.Length; i++)
            {
                Assert.Same(hosts[i], areas.Panel.HostOf(leaves[i]));
                Assert.NotNull(hosts[i].GetVisualRoot());
                Assert.True(hosts[i].IsVisible);
                Assert.Equal(bounds[i], hosts[i].Bounds);
            }

            Assert.Equal(2, areas.Panel.GetVisualDescendants().OfType<GridSplitter>().Count());
        }

        [AvaloniaFact]
        public void ToggleMaximizeCommand_TwoCalls_MaximizesTheAreaUnderThePointerThenRestores()
        {
            using var areas = ShowWithPointer();
            var tabs = areas.HostOf(areas.Tabs);
            areas.MoveOver(areas.Tabs);

            areas.Panel.ToggleMaximizeCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();

            Assert.Same(areas.Tabs, areas.Areas.Maximized);
            Assert.True(tabs.IsVisible);
            Assert.False(areas.HostOf(areas.Tree).IsVisible);

            areas.Panel.ToggleMaximizeCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();

            Assert.Null(areas.Areas.Maximized);
            Assert.True(tabs.IsVisible);
            Assert.True(areas.HostOf(areas.Tree).IsVisible);
            Assert.NotNull(tabs.GetVisualRoot());
        }

        [AvaloniaFact]
        public void ToggleMaximizeCommand_NoAreaUnderThePointer_DoesNothing()
        {
            using var areas = Show(0.3);

            areas.Panel.ToggleMaximizeCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();

            Assert.Null(areas.Panel.AreaUnderPointer);
            Assert.Null(areas.Areas.Maximized);
            Assert.All(new[] { areas.Tree, areas.Inspector, areas.Tabs }, leaf => Assert.True(areas.HostOf(leaf).IsVisible));
        }

        [AvaloniaFact]
        public void JoinArea_TheMaximizedLeafLeaves_ShowsTheTreeAgain()
        {
            using var areas = Show(0.3);
            var tree = areas.HostOf(areas.Tree);
            areas.Areas.MaximizeArea(areas.Inspector);
            Dispatcher.UIThread.RunJobs();

            areas.Areas.JoinArea(areas.Inner, AreaSide.Second);
            Dispatcher.UIThread.RunJobs();

            Assert.Null(areas.Areas.Maximized);
            Assert.True(tree.IsVisible);
            Assert.NotNull(tree.GetVisualRoot());
            Assert.NotNull(areas.HostOf(areas.Tabs).GetVisualRoot());
            Assert.Null(areas.Panel.HostOf(areas.Inspector));
        }

        [AvaloniaFact]
        public void RightPress_WhileAnAreaIsMaximized_OpensNoAreaOptions()
        {
            using var areas = ShowWithPointer();
            var root = areas.Root;
            var edge = areas.EdgeOf(root);
            var center = PointerInput.CenterOf(areas.Window, edge);
            areas.MoveOver(areas.Tree);
            areas.Panel.ToggleMaximizeCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();

            PointerInput.Click(areas.Window, center, MouseButton.Right);

            Assert.Null(areas.Panel.OpenMenuOf(edge));
            Assert.Same(root, areas.Areas.Root);
            Assert.Same(areas.Tree, areas.Areas.Maximized);
        }

        private static Border ContentOf(AreaScreen shown, AreaLeaf leaf) => Assert.IsType<Border>(shown.HostOf(leaf).Child);

        private static void AssertAreaEntry(MenuItem entry)
        {
            Assert.Equal(AreaOptionsMenu.Title, entry.Header);
            Assert.Equal(AreaOptionsMenu.EntryId, MenuAnchor.GetId(entry));
            var entries = entry.ItemsSource!.OfType<MenuItem>().ToList();
            Assert.Equal(new object?[] { "Vertical Split", "Horizontal Split", "-", "Toggle Maximize Area", "Close Area" }, entries.Select(entry => entry.Header));
            Assert.Equal(new[] { AreaOptionsMenu.SplitVerticalId, AreaOptionsMenu.SplitHorizontalId, AreaOptionsMenu.MaximizeId, AreaOptionsMenu.CloseId },
                entries.Select(MenuAnchor.GetId).OfType<string>());
        }

        [AvaloniaFact]
        public void RightClick_AnAreaWithNoMenu_OpensTheAreaMenuWithItsAnchorEntryOnThePointer()
        {
            using var shown = ShowWithPointer();
            var host = shown.HostOf(shown.Inspector);
            var point = PointerInput.CenterOf(shown.Window, host) + new Point(30, 20);

            PointerInput.Click(shown.Window, point, MouseButton.Right);

            var menu = Assert.IsType<ContextMenu>(shown.Panel.OpenMenuOf(host));
            var anchor = menu.Items.OfType<MenuItem>().Single(MenuAnchor.GetIsAnchor);
            var middle = anchor.TranslatePoint(new Point(anchor.Bounds.Width / 2, anchor.Bounds.Height / 2), shown.Window)!.Value;
            Assert.True(menu.IsOpen);
            Assert.Equal(point.Y, middle.Y, Tolerance);
            Assert.Equal(PlacementMode.Custom, menu.Placement);
            menu.Close();
        }

        private static Border TitledContent()
        {
            var content = new Border { Background = Brushes.Transparent };
            var builder = new ContextMenuTitled(content, "content", () => "Content");
            builder.Action("content.one", "One", () => { });
            builder.Action("content.two", "Two", () => { });
            content.ContextMenu = builder.Build();
            return content;
        }

        [AvaloniaFact]
        public void Open_ATitledContentMenu_EndsWithALineAndTheAreaEntry()
        {
            using var shown = ShowWithContent(TitledContent);
            var content = ContentOf(shown, shown.Inspector);

            shown.RightClick(content);

            var menu = Assert.IsType<ContextMenu>(content.ContextMenu);
            Assert.True(menu.IsOpen);
            var items = menu.ItemsSource!.OfType<MenuItem>().ToList();
            Assert.Equal("Content", PopupTitle.GetText(menu));
            Assert.Equal(new object?[] { "One", "Two", "-", AreaOptionsMenu.Title }, items.Select(item => item.Header));
            AssertAreaEntry(items[^1]);
            Assert.Null(shown.Panel.OpenMenuOf(shown.HostOf(shown.Inspector)));
            menu.Close();
        }

        [AvaloniaFact]
        public void Open_ATitledContentMenuTwice_HasOneAreaEntry()
        {
            using var shown = ShowWithContent(TitledContent);
            var content = ContentOf(shown, shown.Tabs);
            shown.RightClick(content);
            content.ContextMenu!.Close();
            Dispatcher.UIThread.RunJobs();

            shown.RightClick(content);

            var menu = content.ContextMenu!;
            Assert.True(menu.IsOpen);
            var items = menu.ItemsSource!.OfType<MenuItem>().ToList();
            Assert.Equal("Content", PopupTitle.GetText(menu));
            Assert.Equal(new object?[] { "One", "Two", "-", AreaOptionsMenu.Title }, items.Select(item => item.Header));
            Assert.Single(items, item => MenuAnchor.GetId(item) == AreaOptionsMenu.EntryId);
            AssertAreaEntry(items[^1]);
            menu.Close();
        }

        [AvaloniaFact]
        public void RightClick_OnAContentWithNoMenu_OpensTheAreaMenuOfTheArea()
        {
            using var shown = ShowWithContent(() => new Border { Background = Brushes.Transparent });
            var host = shown.HostOf(shown.Inspector);

            shown.RightClick(ContentOf(shown, shown.Inspector));

            var menu = Assert.IsType<ContextMenu>(shown.Panel.OpenMenuOf(host));
            Assert.True(menu.IsOpen);
            Assert.Equal(AreaOptionsMenu.Title, PopupTitle.GetText(menu));
            Assert.Equal(new object?[] { "Vertical Split", "Horizontal Split", "-", "Toggle Maximize Area", "Close Area" },
                menu.ItemsSource!.OfType<MenuItem>().Select(entry => entry.Header));
            menu.Close();
            Dispatcher.UIThread.RunJobs();
            Assert.Null(shown.Panel.OpenMenuOf(host));
            Assert.Null(host.ContextMenu);
        }

        [AvaloniaFact]
        public void RightClick_InATextBoxOfTheContent_OpensNoAreaMenu()
        {
            using var shown = ShowWithContent(() => new Border { Background = Brushes.Transparent, Child = new TextBox() });
            var host = shown.HostOf(shown.Inspector);
            var text = Assert.IsType<TextBox>(ContentOf(shown, shown.Inspector).Child);

            shown.RightClick(text);

            Assert.Null(shown.Panel.OpenMenuOf(host));
        }

        [AvaloniaFact]
        public void MaximizeArea_WhileAHiddenHostHasTheFocus_MovesTheFocusIntoTheMaximizedHost()
        {
            using var shown = ShowWithContent(() => new Button());
            var tree = shown.HostOf(shown.Tree);
            Assert.True(Assert.IsType<Button>(tree.Child).Focus());
            var focusManager = shown.Window.FocusManager!;

            shown.Areas.MaximizeArea(shown.Inspector);
            Dispatcher.UIThread.RunJobs();

            var focused = Assert.IsAssignableFrom<Visual>(focusManager.GetFocusedElement());
            Assert.False(tree.IsVisualAncestorOf(focused));
            Assert.Same(shown.HostOf(shown.Inspector).Child, focused);

            shown.Areas.RestoreAreas();
            Dispatcher.UIThread.RunJobs();

            Assert.Same(shown.HostOf(shown.Inspector).Child, focusManager.GetFocusedElement());
        }

        private static void Reattach(AreaScreen areas)
        {
            areas.Window.Content = null;
            Dispatcher.UIThread.RunJobs();
            areas.Window.Content = areas.Panel;
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Attach_AfterADetach_KeepsTheHostsAndFollowsTheTree()
        {
            using var areas = Show(0.3);
            var leaves = new[] { areas.Tree, areas.Inspector, areas.Tabs };
            var hosts = leaves.Select(leaf => areas.HostOf(leaf)).ToList();
            var edge = areas.EdgeOf(areas.Root);

            Reattach(areas);

            for (var i = 0; i < leaves.Length; i++)
            {
                Assert.Same(hosts[i], areas.Panel.HostOf(leaves[i]));
                Assert.NotNull(hosts[i].GetVisualRoot());
            }

            Assert.Same(edge, areas.EdgeOf(areas.Root));
            areas.Root.Ratio = 0.5;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(areas.Panel.Bounds.Width * 0.5, hosts[0].Bounds.Width, ColumnTolerance);
        }

        [AvaloniaFact]
        public void Attach_AfterASplitWhileDetached_ShowsTheNewAreaAndKeepsTheOtherHosts()
        {
            using var areas = Show(0.3);
            var inspector = areas.HostOf(areas.Inspector);
            areas.Window.Content = null;
            Dispatcher.UIThread.RunJobs();

            var split = areas.Areas.SplitArea(areas.Tabs, SplitDirection.Horizontal);
            areas.Window.Content = areas.Panel;
            Dispatcher.UIThread.RunJobs();

            Assert.Same(inspector, areas.Panel.HostOf(areas.Inspector));
            var added = areas.HostOf((AreaLeaf)split.Second);
            Assert.NotNull(added.GetVisualRoot());
            Assert.True(added.Bounds.X > areas.HostOf(areas.Tabs).Bounds.X);
        }

        [AvaloniaFact]
        public void MaximizeArea_InAStackPanel_KeepsADesiredSizeAboveZero()
        {
            var areas = new AreaScreen(0.3);
            areas.Panel.Tree = areas.Areas;
            var window = TestWindow.Show(new StackPanel { Children = { areas.Panel } }, WindowWidth, WindowHeight);

            areas.Areas.MaximizeArea(areas.Inspector);
            Dispatcher.UIThread.RunJobs();

            Assert.True(areas.Panel.DesiredSize.Height > 0, $"The panel asks for {areas.Panel.DesiredSize.Height}.");
            window.Close();
        }

        [AvaloniaFact]
        public void SplitArea_AnAreaInTheMiddle_PutsTheHostsInTheReadingOrderOfTheLeaves()
        {
            using var areas = Show(0.3);

            areas.Areas.SplitArea(areas.Inspector, SplitDirection.Horizontal);
            Dispatcher.UIThread.RunJobs();

            var children = areas.Panel.Children;
            Assert.Equal(areas.Areas.Leaves(), children.Take(children.Count - 3).Select(child => Assert.IsType<AreaLeaf>(child.DataContext)));
            Assert.IsNotType<Border>(children[^3]);
            Assert.Same(areas.Panel.SplitHighlight, children[^2]);
            Assert.Same(areas.Panel.SplitLine, children.Last());
        }

        // A point in the Inspector, at the offset from its center along X.
        private static Point InInspector(AreaScreen areas, double offset)
        {
            var center = PointerInput.CenterOf(areas.Window, areas.HostOf(areas.Inspector));
            return new Point(center.X + offset, center.Y);
        }

        private static void StartSplitOfInspector(AreaScreen areas)
        {
            areas.Panel.StartSplit(areas.Inspector, SplitDirection.Horizontal);
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void StartSplit_AfterAPointerMove_ShowsTheLineAtThePointerAndTheLineFollowsTheNextMove()
        {
            using var areas = ShowWithPointer();
            var host = areas.HostOf(areas.Inspector);
            var line = areas.Panel.SplitLine;
            var offset = LineOffset;
            PointerInput.Move(areas.Window, InInspector(areas, offset));

            StartSplitOfInspector(areas);

            Assert.True(line.IsVisible);
            Assert.Equal(InInspector(areas, offset).X, PointerInput.CenterOf(areas.Window, line).X, Tolerance);
            Assert.Equal(Tokens.Get<double>("SplitterIndicatorSize"), line.Bounds.Width, Tolerance);
            Assert.Equal(host.Bounds.Height, line.Bounds.Height, Tolerance);
            Assert.Equal(host.Bounds.Y, line.Bounds.Y, Tolerance);

            PointerInput.Move(areas.Window, InInspector(areas, -offset));

            Assert.Equal(InInspector(areas, -offset).X, PointerInput.CenterOf(areas.Window, line).X, Tolerance);
            Assert.IsType<AreaSplitMode>(areas.Panel.SplitMode).CancelMode();
        }

        [AvaloniaFact]
        public void LeftPress_InTheSplitMode_SplitsAtTheLineAndTheContentGetsNoClick()
        {
            var clicks = 0;
            using var areas = ShowWithContent(() =>
            {
                var button = new Button { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
                button.Click += (_, _) => clicks++;
                return button;
            });
            var host = areas.HostOf(areas.Inspector);
            var at = InInspector(areas, LineOffset);
            var left = host.TranslatePoint(default, areas.Window)!.Value.X;
            var expected = (at.X - left) / host.Bounds.Width;
            PointerInput.Click(areas.Window, at);
            Assert.Equal(1, clicks);

            StartSplitOfInspector(areas);
            PointerInput.Click(areas.Window, at);

            Assert.Equal(1, clicks);
            var split = Assert.IsType<AreaSplit>(areas.Inner.First);
            Assert.Equal(SplitDirection.Horizontal, split.Direction);
            Assert.Same(areas.Inspector, split.First);
            Assert.Equal(expected, split.Ratio, 0.01);
            Assert.False(areas.Panel.SplitLine.IsVisible);
            Assert.False(areas.Panel.SplitHighlight.IsHitTestVisible);
            Assert.Null(areas.Panel.SplitHighlight.Cursor);
        }

        [AvaloniaFact]
        public void RightPress_InTheSplitMode_KeepsTheTreeAndOpensNoAreaMenu()
        {
            using var areas = ShowWithPointer();
            var root = areas.Root;
            StartSplitOfInspector(areas);

            PointerInput.Click(areas.Window, InInspector(areas, 0), MouseButton.Right);

            Assert.Same(root, areas.Areas.Root);
            Assert.Same(areas.Inspector, areas.Inner.First);
            Assert.Null(areas.Panel.OpenMenuOf(areas.HostOf(areas.Inspector)));
            Assert.False(areas.Panel.SplitLine.IsVisible);
            Assert.False(areas.Panel.SplitHighlight.IsVisible);
            Assert.False(areas.Panel.SplitHighlight.IsHitTestVisible);
            Assert.Null(areas.Panel.SplitHighlight.Cursor);
            Assert.Null(areas.Panel.SplitMode);
        }

        [AvaloniaFact]
        public void StartSplit_AnArea_ShowsTheHighlightOverItsHostWithTheTokenBrush()
        {
            using var areas = ShowWithPointer();
            var highlight = areas.Panel.SplitHighlight;

            StartSplitOfInspector(areas);

            Assert.True(highlight.IsVisible);
            Assert.Equal(areas.HostOf(areas.Inspector).Bounds, highlight.Bounds);
            Assert.Same(Tokens.Get<IBrush>(PanelAreas.SplitHighlightBrushKey), highlight.Background);
            Assert.IsType<AreaSplitMode>(areas.Panel.SplitMode).CancelMode();
        }

        [AvaloniaFact]
        public void StartSplit_SideBySide_TheHighlightTakesThePointerWithTheCursorOfAVerticalEdge()
        {
            using var areas = ShowWithPointer();
            var highlight = areas.Panel.SplitHighlight;

            StartSplitOfInspector(areas);
            TestWindow.Render();

            Assert.True(highlight.IsHitTestVisible);
            Assert.Equal(StandardCursorType.SizeWestEast.ToString(), highlight.Cursor?.ToString());
            Assert.Same(highlight, areas.Window.InputHitTest(InInspector(areas, 0)));
            Assert.IsType<AreaSplitMode>(areas.Panel.SplitMode).CancelMode();
        }

        [AvaloniaFact]
        public void StartSplit_TopToBottom_TheHighlightTakesThePointerWithTheCursorOfAHorizontalEdge()
        {
            using var areas = ShowWithPointer();
            var highlight = areas.Panel.SplitHighlight;

            areas.Panel.StartSplit(areas.Inspector, SplitDirection.Vertical);
            Dispatcher.UIThread.RunJobs();

            Assert.True(highlight.IsHitTestVisible);
            Assert.Equal(StandardCursorType.SizeNorthSouth.ToString(), highlight.Cursor?.ToString());
            Assert.IsType<AreaSplitMode>(areas.Panel.SplitMode).CancelMode();
        }

        [AvaloniaFact]
        public void PointerMove_IntoAnotherAreaInTheSplitMode_MovesTheLineAndTheHighlightThere()
        {
            using var areas = ShowWithPointer();
            var inspector = areas.HostOf(areas.Inspector);
            var line = areas.Panel.SplitLine;
            areas.MoveOver(areas.Tree);
            areas.Panel.StartSplit(areas.Tree, SplitDirection.Horizontal);
            Dispatcher.UIThread.RunJobs();

            PointerInput.Move(areas.Window, InInspector(areas, LineOffset));

            Assert.Same(areas.Inspector, Assert.IsType<AreaSplitMode>(areas.Panel.SplitMode).Area);
            Assert.Equal(inspector.Bounds, areas.Panel.SplitHighlight.Bounds);
            Assert.Equal(InInspector(areas, LineOffset).X, PointerInput.CenterOf(areas.Window, line).X, Tolerance);
            Assert.Equal(inspector.Bounds.Y, line.Bounds.Y, Tolerance);
            Assert.Equal(inspector.Bounds.Height, line.Bounds.Height, Tolerance);
            areas.Panel.SplitMode!.CancelMode();
        }

        [AvaloniaFact]
        public void LeftPress_AfterAMoveIntoAnotherArea_SplitsThatAreaAndHidesTheHighlight()
        {
            using var areas = ShowWithPointer();
            areas.MoveOver(areas.Tree);
            areas.Panel.StartSplit(areas.Tree, SplitDirection.Horizontal);
            Dispatcher.UIThread.RunJobs();
            var at = InInspector(areas, LineOffset);
            PointerInput.Move(areas.Window, at);

            PointerInput.Click(areas.Window, at);

            var split = Assert.IsType<AreaSplit>(areas.Inner.First);
            Assert.Same(areas.Inspector, split.First);
            Assert.Same(areas.Tree, areas.Root.First);
            Assert.False(areas.Panel.SplitHighlight.IsVisible);
            Assert.False(areas.Panel.SplitLine.IsVisible);
        }

        [AvaloniaFact]
        public void Escape_InTheSplitMode_KeepsTheTreeAndHidesTheLine()
        {
            using var areas = ShowWithPointer();
            var root = areas.Root;
            StartSplitOfInspector(areas);

            areas.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            Dispatcher.UIThread.RunJobs();

            Assert.Same(root, areas.Areas.Root);
            Assert.Same(areas.Inspector, areas.Inner.First);
            Assert.False(areas.Panel.SplitLine.IsVisible);
            Assert.Null(areas.Panel.SplitMode);

            PointerInput.Click(areas.Window, InInspector(areas, 0));

            Assert.Same(areas.Inspector, areas.Inner.First);
        }
    }
}
