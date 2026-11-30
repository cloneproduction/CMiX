// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Areas;
using CMiX.UI.Menus;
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

        // The edge of a split of columns keeps the gap of the column splitter of the main window.
        private static double ColumnTolerance => Tokens.SpacingSM;

        private sealed class ThreeAreas
        {
            public AreaLeaf Tree { get; } = new("Tree");
            public AreaLeaf Inspector { get; } = new("Inspector");
            public AreaLeaf Tabs { get; } = new("Tabs");
            public AreaTree Areas { get; }
            public PanelAreas Panel { get; } = new();

            public ThreeAreas(double treeRatio)
            {
                Areas = new AreaTree(new AreaSplit(SplitDirection.Horizontal, treeRatio, Tree,
                    new AreaSplit(SplitDirection.Vertical, 0.6, Inspector, Tabs)));
            }
        }

        private static ThreeAreas Show(double treeRatio)
        {
            var areas = new ThreeAreas(treeRatio);
            areas.Panel.Tree = areas.Areas;
            TestWindow.Show(areas.Panel, WindowWidth, WindowHeight);
            return areas;
        }

        private static Border Host(ThreeAreas areas, AreaLeaf leaf) => Assert.IsType<Border>(areas.Panel.HostOf(leaf));

        private static void Settle()
        {
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Show_ThreeAreas_TheBoundsFollowTheRatios()
        {
            var areas = Show(0.3);
            var width = areas.Panel.Bounds.Width;
            var height = areas.Panel.Bounds.Height;

            var tree = Host(areas, areas.Tree).Bounds;
            var inspector = Host(areas, areas.Inspector).Bounds;
            var tabs = Host(areas, areas.Tabs).Bounds;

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
            var areas = Show(0.3);
            var split = Assert.IsType<AreaSplit>(areas.Areas.Root);

            split.Ratio = 0.5;
            Settle();

            Assert.Equal(areas.Panel.Bounds.Width * 0.5, Host(areas, areas.Tree).Bounds.Width, ColumnTolerance);
        }

        [AvaloniaFact]
        public void SplitArea_ALeaf_AddsAHostAndKeepsTheOtherHosts()
        {
            var areas = Show(0.3);
            var tree = Host(areas, areas.Tree);
            var inspector = Host(areas, areas.Inspector);
            var inspectorContent = inspector.Child;
            var tabs = Host(areas, areas.Tabs);

            var split = areas.Areas.SplitArea(areas.Inspector, SplitDirection.Horizontal);
            Settle();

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
            Settle();

            Assert.Same(host, panel.HostOf(leaf));
            Assert.NotNull(host!.GetVisualRoot());
            Assert.Equal(panel.Bounds.Width / 2, host.Bounds.Width, ColumnTolerance);
        }

        [AvaloniaFact]
        public void JoinArea_ASplit_RemovesAHostAndKeepsTheOther()
        {
            var areas = Show(0.3);
            var inspector = Host(areas, areas.Inspector);
            var tabs = Host(areas, areas.Tabs);
            var split = Assert.IsType<AreaSplit>(((AreaSplit)areas.Areas.Root).Second);

            areas.Areas.JoinArea(split, AreaSide.First);
            Settle();

            Assert.Null(areas.Panel.HostOf(areas.Tabs));
            Assert.Null(tabs.GetVisualRoot());
            Assert.Same(inspector, areas.Panel.HostOf(areas.Inspector));
            Assert.Equal(areas.Panel.Bounds.Height, inspector.Bounds.Height, Tolerance);
            Assert.Equal(2, areas.Panel.GetVisualDescendants().OfType<Border>().Count(b => b.DataContext is AreaLeaf));
        }

        [AvaloniaFact]
        public void JoinArea_TheRoot_ShowsTheKeptChild()
        {
            var areas = Show(0.3);
            var tree = Host(areas, areas.Tree);

            areas.Areas.JoinArea((AreaSplit)areas.Areas.Root, AreaSide.First);
            Settle();

            Assert.Same(tree, areas.Panel.Child);
            Assert.Null(areas.Panel.HostOf(areas.Inspector));
            Assert.Equal(areas.Panel.Bounds.Width, tree.Bounds.Width, Tolerance);
        }

        [AvaloniaFact]
        public void SwapAreas_ASplit_KeepsBothHostsAndExchangesTheirPlaces()
        {
            var areas = Show(0.3);
            var tree = Host(areas, areas.Tree);
            var split = (AreaSplit)areas.Areas.Root;
            var right = ((Grid)areas.Panel.Child!).Children.Single(c => c != tree && c is not GridSplitter);

            areas.Areas.SwapAreas(split);
            Settle();

            Assert.Same(tree, areas.Panel.HostOf(areas.Tree));
            Assert.Same(right, ((Grid)areas.Panel.Child!).Children.Single(c => c != tree && c is not GridSplitter));
            Assert.Equal(2, Grid.GetColumn(tree));
            Assert.Equal(0, Grid.GetColumn(right));
            Assert.Equal(areas.Panel.Bounds.Width * 0.3, tree.Bounds.Width, ColumnTolerance);
            Assert.Equal(areas.Panel.Bounds.Width * 0.7, tree.Bounds.X, ColumnTolerance);
            Assert.Same(areas.Panel.EdgeOf(split), ((Grid)areas.Panel.Child!).Children.Last());
        }

        [AvaloniaFact]
        public void Show_ASmallRatio_KeepsTheHostAtTheLeastSize()
        {
            var areas = Show(0.1);
            var least = Tokens.Get<double>(PanelAreas.AreaMinSizeKey);

            foreach (var leaf in new[] { areas.Tree, areas.Inspector, areas.Tabs })
            {
                var bounds = Host(areas, leaf).Bounds;
                Assert.True(bounds.Width >= least - Tolerance, $"{leaf.Key} is {bounds.Width} wide.");
                Assert.True(bounds.Height >= least - Tolerance, $"{leaf.Key} is {bounds.Height} high.");
            }
        }

        [AvaloniaFact]
        public void LeafTemplate_Set_BuildsTheContentOfEachLeaf()
        {
            var areas = new ThreeAreas(0.3);
            areas.Panel.LeafTemplate = new FuncDataTemplate<AreaLeaf>((leaf, _) => new TextBox { Text = leaf.Key });
            areas.Panel.Tree = areas.Areas;
            TestWindow.Show(areas.Panel, WindowWidth, WindowHeight);

            var content = Assert.IsType<TextBox>(Host(areas, areas.Inspector).Child);
            Assert.Equal("Inspector", content.Text);
            Assert.Same(areas.Inspector, content.DataContext);
        }

        [AvaloniaFact]
        public void LeafTemplate_Null_ShowsTheKey()
        {
            var areas = Show(0.3);

            var key = Assert.IsType<TextBlock>(Host(areas, areas.Tabs).Child);
            Assert.Equal("Tabs", key.Text);

            areas.Tabs.Key = "Layers";
            Settle();

            Assert.Equal("Layers", key.Text);
        }

        [AvaloniaFact]
        public void PointerEntered_AHost_SetsTheAreaUnderPointer()
        {
            var areas = new ThreeAreas(0.3);
            areas.Panel.LeafTemplate = new FuncDataTemplate<AreaLeaf>((leaf, _) => new Panel { Background = Brushes.Transparent });
            areas.Panel.Tree = areas.Areas;
            var window = TestWindow.Show(areas.Panel, WindowWidth, WindowHeight);
            TestWindow.Render();
            var inspector = Host(areas, areas.Inspector);
            var center = inspector.TranslatePoint(new Point(inspector.Bounds.Width / 2, inspector.Bounds.Height / 2), window)!.Value;

            window.MouseMove(center);
            Settle();

            Assert.Same(areas.Inspector, areas.Panel.AreaUnderPointer);
        }

        private static GridSplitter Edge(ThreeAreas areas, AreaSplit split) => Assert.IsType<GridSplitter>(areas.Panel.EdgeOf(split));

        private static AreaSplit Inner(ThreeAreas areas) => Assert.IsType<AreaSplit>(((AreaSplit)areas.Areas.Root).Second);

        [AvaloniaFact]
        public void Show_ThreeAreas_EachSplitHasOneEdgeThatFollowsItsDirection()
        {
            var areas = Show(0.3);
            var root = (AreaSplit)areas.Areas.Root;
            var columns = Edge(areas, root);
            var rows = Edge(areas, Inner(areas));

            Assert.Equal(2, areas.Panel.GetVisualDescendants().OfType<GridSplitter>().Count());
            foreach (var edge in new[] { columns, rows })
            {
                var grid = Assert.IsType<Grid>(edge.Parent);
                Assert.Contains(PanelAreas.EdgeClass, edge.Classes);
                Assert.Same(Tokens.Theme("GridSplitterCMiX"), edge.Theme);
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
            var areas = Show(0.3);
            var tree = Host(areas, areas.Tree).Bounds;
            var inspector = Host(areas, areas.Inspector).Bounds;
            var tabs = Host(areas, areas.Tabs).Bounds;
            var overlap = Tokens.Get<Thickness>("SplitterColumnOverlap");
            var gap = Tokens.Get<double>("SplitterSize") + overlap.Left + overlap.Right;

            Assert.Equal(inspector.Bottom, tabs.Y, Tolerance);
            Assert.Equal(areas.Panel.Bounds.Height, inspector.Height + tabs.Height, Tolerance);
            var right = Assert.IsType<Grid>(Edge(areas, Inner(areas)).Parent).Bounds;
            Assert.Equal(gap, right.X - tree.Right, Tolerance);
            Assert.True(gap <= ColumnTolerance, $"The column edge takes {gap}.");
        }

        [AvaloniaFact]
        public void Drag_TheEdge_ChangesTheRatioAndTheCellsFollow()
        {
            var areas = new ThreeAreas(0.3);
            areas.Panel.LeafTemplate = new FuncDataTemplate<AreaLeaf>((leaf, _) => new Panel { Background = Brushes.Transparent });
            areas.Panel.Tree = areas.Areas;
            var window = TestWindow.Show(areas.Panel, WindowWidth, WindowHeight);
            TestWindow.Render();
            var split = (AreaSplit)areas.Areas.Root;
            var edge = Edge(areas, split);
            var tree = Host(areas, areas.Tree);
            var inspector = Host(areas, areas.Inspector);
            var cells = tree.Bounds.Width + inspector.Bounds.Width;
            var distance = Tokens.Get<double>(PanelAreas.AreaMinSizeKey) / 2;
            var expected = (tree.Bounds.Width + distance) / cells;
            var start = edge.TranslatePoint(new Point(edge.Bounds.Width / 2, edge.Bounds.Height / 2), window)!.Value;

            window.MouseMove(start);
            Settle();
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(new Point(start.X + distance, start.Y));
            Settle();
            window.MouseUp(new Point(start.X + distance, start.Y), MouseButton.Left);
            Settle();

            Assert.Equal(expected, split.Ratio, 0.01);
            Assert.Equal(GridUnitType.Star, ((Grid)edge.Parent!).ColumnDefinitions[0].Width.GridUnitType);
            Assert.Equal(split.Ratio, ((Grid)edge.Parent!).ColumnDefinitions[0].Width.Value, 0.0001);
            Assert.Equal(cells * split.Ratio, tree.Bounds.Width, Tolerance);
            Assert.Equal(cells * (1 - split.Ratio), inspector.Bounds.Width, Tolerance);
        }

        [AvaloniaFact]
        public void Direction_Changed_TurnsTheEdge()
        {
            var areas = Show(0.3);
            var inner = Inner(areas);
            var edge = Edge(areas, inner);
            var grid = Assert.IsType<Grid>(edge.Parent);

            inner.Direction = SplitDirection.Horizontal;
            Settle();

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
            Assert.True(Host(areas, areas.Tabs).Bounds.X > Host(areas, areas.Inspector).Bounds.X);
        }

        private sealed class ShownAreas
        {
            public ShownAreas(ThreeAreas areas, Window window)
            {
                Areas = areas;
                Window = window;
            }

            public ThreeAreas Areas { get; }

            public Window Window { get; }
        }

        // The leaves have a content that the pointer can hit.
        private static ShownAreas ShowWithPointer()
        {
            var areas = new ThreeAreas(0.3);
            areas.Panel.LeafTemplate = new FuncDataTemplate<AreaLeaf>((leaf, _) => new Panel { Background = Brushes.Transparent });
            areas.Panel.Tree = areas.Areas;
            var window = TestWindow.Show(areas.Panel, WindowWidth, WindowHeight);
            TestWindow.Render();
            return new ShownAreas(areas, window);
        }

        private static Point CenterOf(Control control, Window window) =>
            control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

        private static void MoveOver(ShownAreas shown, AreaLeaf leaf)
        {
            shown.Window.MouseMove(CenterOf(Host(shown.Areas, leaf), shown.Window));
            Settle();
        }

        [AvaloniaFact]
        public void MaximizeArea_ALeaf_ShowsOnlyItsHostWithTheBoundsOfTheControl()
        {
            var areas = Show(0.3);
            var inspector = Host(areas, areas.Inspector);
            var content = inspector.Child;

            areas.Areas.MaximizeArea(areas.Inspector);
            Settle();

            Assert.Same(inspector, areas.Panel.HostOf(areas.Inspector));
            Assert.Same(inspector, areas.Panel.Child);
            Assert.Same(content, inspector.Child);
            Assert.Equal(areas.Panel.Bounds.Width, inspector.Bounds.Width, Tolerance);
            Assert.Equal(areas.Panel.Bounds.Height, inspector.Bounds.Height, Tolerance);
            Assert.Null(Host(areas, areas.Tree).GetVisualRoot());
            Assert.Null(Host(areas, areas.Tabs).GetVisualRoot());
            Assert.Single(areas.Panel.GetVisualDescendants().OfType<Border>(), b => b.DataContext is AreaLeaf);
            Assert.Empty(areas.Panel.GetVisualDescendants().OfType<GridSplitter>());
        }

        [AvaloniaFact]
        public void RestoreAreas_AfterAMaximize_ShowsTheSameHostsWithTheSameBounds()
        {
            var areas = Show(0.3);
            var leaves = new[] { areas.Tree, areas.Inspector, areas.Tabs };
            var hosts = leaves.Select(leaf => Host(areas, leaf)).ToList();
            var bounds = hosts.Select(host => host.Bounds).ToList();

            areas.Areas.MaximizeArea(areas.Inspector);
            Settle();
            areas.Areas.RestoreAreas();
            Settle();

            for (var i = 0; i < leaves.Length; i++)
            {
                Assert.Same(hosts[i], areas.Panel.HostOf(leaves[i]));
                Assert.NotNull(hosts[i].GetVisualRoot());
                Assert.Equal(bounds[i], hosts[i].Bounds);
            }

            Assert.Equal(2, areas.Panel.GetVisualDescendants().OfType<GridSplitter>().Count());
        }

        [AvaloniaFact]
        public void ToggleMaximizeCommand_TwoCalls_MaximizesTheAreaUnderThePointerThenRestores()
        {
            var shown = ShowWithPointer();
            var areas = shown.Areas;
            var tabs = Host(areas, areas.Tabs);
            MoveOver(shown, areas.Tabs);

            areas.Panel.ToggleMaximizeCommand.Execute(null);
            Settle();

            Assert.Same(areas.Tabs, areas.Areas.Maximized);
            Assert.Same(tabs, areas.Panel.Child);

            areas.Panel.ToggleMaximizeCommand.Execute(null);
            Settle();

            Assert.Null(areas.Areas.Maximized);
            Assert.IsType<Grid>(areas.Panel.Child);
            Assert.NotNull(tabs.GetVisualRoot());
        }

        [AvaloniaFact]
        public void ToggleMaximizeCommand_NoAreaUnderThePointer_DoesNothing()
        {
            var areas = Show(0.3);
            var root = areas.Panel.Child;

            areas.Panel.ToggleMaximizeCommand.Execute(null);
            Settle();

            Assert.Null(areas.Panel.AreaUnderPointer);
            Assert.Null(areas.Areas.Maximized);
            Assert.Same(root, areas.Panel.Child);
        }

        [AvaloniaFact]
        public void JoinArea_TheMaximizedLeafLeaves_ShowsTheTreeAgain()
        {
            var areas = Show(0.3);
            var tree = Host(areas, areas.Tree);
            areas.Areas.MaximizeArea(areas.Inspector);
            Settle();

            areas.Areas.JoinArea(Inner(areas), AreaSide.Second);
            Settle();

            Assert.Null(areas.Areas.Maximized);
            Assert.IsType<Grid>(areas.Panel.Child);
            Assert.NotNull(tree.GetVisualRoot());
            Assert.NotNull(Host(areas, areas.Tabs).GetVisualRoot());
            Assert.Null(areas.Panel.HostOf(areas.Inspector));
        }

        [AvaloniaFact]
        public void RightPress_WhileAnAreaIsMaximized_OpensNoAreaOptions()
        {
            var shown = ShowWithPointer();
            var areas = shown.Areas;
            var root = (AreaSplit)areas.Areas.Root;
            var edge = Edge(areas, root);
            var center = CenterOf(edge, shown.Window);
            MoveOver(shown, areas.Tree);
            areas.Panel.ToggleMaximizeCommand.Execute(null);
            Settle();

            shown.Window.MouseMove(center);
            Settle();
            shown.Window.MouseDown(center, MouseButton.Right);
            Settle();
            shown.Window.MouseUp(center, MouseButton.Right);
            Settle();

            Assert.Null(edge.ContextMenu);
            Assert.Same(root, areas.Areas.Root);
            Assert.Same(areas.Tree, areas.Areas.Maximized);
        }

        // Each leaf shows the content that the function builds.
        private static ShownAreas ShowWithContent(Func<Control> content)
        {
            var areas = new ThreeAreas(0.3);
            areas.Panel.LeafTemplate = new FuncDataTemplate<AreaLeaf>((leaf, _) => content());
            areas.Panel.Tree = areas.Areas;
            var window = TestWindow.Show(areas.Panel, WindowWidth, WindowHeight);
            TestWindow.Render();
            return new ShownAreas(areas, window);
        }

        private static Border ContentOf(ShownAreas shown, AreaLeaf leaf) => Assert.IsType<Border>(Host(shown.Areas, leaf).Child);

        private static void RightClick(ShownAreas shown, Control control)
        {
            var center = CenterOf(control, shown.Window);
            shown.Window.MouseMove(center);
            Settle();
            shown.Window.MouseDown(center, MouseButton.Right);
            Settle();
            shown.Window.MouseUp(center, MouseButton.Right);
            Settle();
        }

        private static void AssertAreaEntry(MenuItem entry)
        {
            Assert.Equal(AreaOptionsMenu.Title, entry.Header);
            Assert.Equal(AreaOptionsMenu.EntryId, MenuAnchor.GetId(entry));
            var rows = entry.ItemsSource!.OfType<MenuItem>().ToList();
            Assert.Equal(new object?[] { "Vertical Split", "Horizontal Split", "-", "Toggle Maximize Area", "Close Area" }, rows.Select(row => row.Header));
            Assert.Equal(new[] { AreaOptionsMenu.SplitVerticalId, AreaOptionsMenu.SplitHorizontalId, AreaOptionsMenu.MaximizeId, AreaOptionsMenu.CloseId },
                rows.Select(MenuAnchor.GetId).OfType<string>());
        }

        [AvaloniaFact]
        public void Open_AContentMenuWithTwoRows_EndsWithALineAndTheAreaRow()
        {
            var shown = ShowWithContent(() => new Border
            {
                Background = Brushes.Transparent,
                ContextMenu = new ContextMenu { Items = { new MenuItem { Header = "One" }, new MenuItem { Header = "Two" } } },
            });
            var content = ContentOf(shown, shown.Areas.Inspector);

            RightClick(shown, content);

            var menu = Assert.IsType<ContextMenu>(content.ContextMenu);
            Assert.True(menu.IsOpen);
            var items = menu.Items.OfType<MenuItem>().ToList();
            Assert.Equal(new object?[] { "One", "Two", "-", AreaOptionsMenu.Title }, items.Select(item => item.Header));
            AssertAreaEntry(items[3]);
            Assert.Null(Host(shown.Areas, shown.Areas.Inspector).ContextMenu);
            menu.Close();
        }

        [AvaloniaFact]
        public void Open_ATitledContentMenuTwice_HasOneAreaRow()
        {
            var shown = ShowWithContent(() =>
            {
                var content = new Border { Background = Brushes.Transparent };
                var builder = new ContextMenuTitled(content, () => "Content");
                builder.Action("content.one", "One", () => { });
                builder.Action("content.two", "Two", () => { });
                content.ContextMenu = builder.Build();
                return content;
            });
            var content = ContentOf(shown, shown.Areas.Tabs);
            RightClick(shown, content);
            content.ContextMenu!.Close();
            Settle();

            RightClick(shown, content);

            var menu = content.ContextMenu!;
            Assert.True(menu.IsOpen);
            var items = menu.ItemsSource!.OfType<MenuItem>().ToList();
            Assert.Equal(new object?[] { "Content", "-", "One", "Two", "-", AreaOptionsMenu.Title }, items.Select(item => item.Header));
            Assert.Single(items, item => MenuAnchor.GetId(item) == AreaOptionsMenu.EntryId);
            AssertAreaEntry(items[^1]);
            menu.Close();
        }

        [AvaloniaFact]
        public void RightClick_OnAContentWithNoMenu_OpensTheAreaMenuOfTheArea()
        {
            var shown = ShowWithContent(() => new Border { Background = Brushes.Transparent });
            var host = Host(shown.Areas, shown.Areas.Inspector);

            RightClick(shown, ContentOf(shown, shown.Areas.Inspector));

            var menu = Assert.IsType<ContextMenu>(host.ContextMenu);
            Assert.True(menu.IsOpen);
            Assert.Equal(new object?[] { AreaOptionsMenu.Title, "-", "Vertical Split", "Horizontal Split", "-", "Toggle Maximize Area", "Close Area" },
                menu.ItemsSource!.OfType<MenuItem>().Select(row => row.Header));
            menu.Close();
            Settle();
            Assert.Null(host.ContextMenu);
        }

        [AvaloniaFact]
        public void RightClick_InATextBoxOfTheContent_OpensNoAreaMenu()
        {
            var shown = ShowWithContent(() => new Border { Background = Brushes.Transparent, Child = new TextBox() });
            var host = Host(shown.Areas, shown.Areas.Inspector);
            var text = Assert.IsType<TextBox>(ContentOf(shown, shown.Areas.Inspector).Child);

            RightClick(shown, text);

            Assert.Null(host.ContextMenu);
        }
    }
}
