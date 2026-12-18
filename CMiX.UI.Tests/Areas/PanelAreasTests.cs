// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Areas;
using CMiX.UI.Areas.Menus;
using CMiX.UI.Areas.Splitting;
using CMiX.UI.Areas.Tree;
using CMiX.UI.Controls.Number;
using CMiX.UI.Converters;
using CMiX.UI.KeyHints;
using CMiX.UI.Menus;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Areas
{
    // The view of a tree of areas: the bounds follow the ratios, and a change of the tree keeps the hosts of the leaves that stay.
    public class PanelAreasTests
    {
        private const double WindowWidth = 900;
        private const double WindowHeight = 600;
        private const double OddWidth = 903;
        private const double OddHeight = 601;
        private const double Tolerance = 1;
        private const double LineOffset = 40;
        private const double LeastHeight = 40;

        // The edge of a split takes SplitterSize between its two areas, so a size is off by at most that gap.
        private static double EdgeTolerance => Tokens.Get<double>("SplitterSize");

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

            Assert.Equal(width * 0.3, tree.Width, EdgeTolerance);
            Assert.Equal(height, tree.Height, Tolerance);
            Assert.Equal(width * 0.7, inspector.Width, EdgeTolerance);
            Assert.Equal(height * 0.6, inspector.Height, EdgeTolerance);
            Assert.Equal(width * 0.7, tabs.Width, EdgeTolerance);
            Assert.Equal(height * 0.4, tabs.Height, EdgeTolerance);
        }

        [AvaloniaFact]
        public void Ratio_Changed_TheBoundsFollow()
        {
            using var areas = Show(0.3);
            var split = Assert.IsType<AreaSplit>(areas.Areas.Root);

            split.Ratio = 0.5;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(areas.Panel.Bounds.Width * 0.5, areas.HostOf(areas.Tree).Bounds.Width, EdgeTolerance);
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
            Assert.Equal(panel.Bounds.Width / 2, host.Bounds.Width, EdgeTolerance);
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
            Assert.Equal(areas.Panel.Bounds.Width * 0.3, tree.Bounds.Width, EdgeTolerance);
            Assert.Equal(areas.Panel.Bounds.Width * 0.7, tree.Bounds.X, EdgeTolerance);
            Assert.Equal(0, inspector.Bounds.X, Tolerance);
            Assert.Same(edge, areas.EdgeOf(split));
            Assert.Equal(tree.Bounds.X, edge.Bounds.Right, Tolerance);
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
            var columns = areas.EdgeOf(areas.Root);
            var rows = areas.EdgeOf(areas.Inner);
            var tree = areas.HostOf(areas.Tree).Bounds;
            var inspector = areas.HostOf(areas.Inspector).Bounds;
            var tabs = areas.HostOf(areas.Tabs).Bounds;
            var children = areas.Panel.Children;

            Assert.Equal(2, areas.Panel.GetVisualDescendants().OfType<GridSplitter>().Count());
            foreach (var edge in new[] { columns, rows })
            {
                Assert.Same(Tokens.Theme(typeof(GridSplitter)), edge.Theme);
                Assert.All(children.Where(child => child.DataContext is AreaLeaf), host => Assert.True(children.IndexOf(host) < children.IndexOf(edge), "The edge is under a host."));
            }

            Assert.Equal(GridResizeDirection.Columns, columns.ResizeDirection);
            Assert.Equal(new Rect(tree.Right, 0, inspector.X - tree.Right, areas.Panel.Bounds.Height), columns.Bounds);
            Assert.Equal(GridResizeDirection.Rows, rows.ResizeDirection);
            Assert.Equal(new Rect(inspector.X, inspector.Bottom, inspector.Width, tabs.Y - inspector.Bottom), rows.Bounds);
        }

        [AvaloniaFact]
        public void Show_ThreeAreas_PutsTheHostsThenTheEdgesInReadingOrder()
        {
            using var areas = Show(0.3);
            var expected = new Control[]
            {
                areas.HostOf(areas.Tree), areas.HostOf(areas.Inspector), areas.HostOf(areas.Tabs),
                areas.EdgeOf(areas.Root), areas.EdgeOf(areas.Inner),
            };

            Assert.Equal(expected, areas.Panel.Children.Take(expected.Length));
        }

        [AvaloniaFact]
        public void Show_ThreeAreas_TheAreasAreSpacingMDApart()
        {
            using var areas = Show(0.3);
            var tree = areas.HostOf(areas.Tree).Bounds;
            var inspector = areas.HostOf(areas.Inspector).Bounds;
            var tabs = areas.HostOf(areas.Tabs).Bounds;
            var gap = Tokens.Get<double>("SpacingMD");

            Assert.Equal(gap, tabs.Y - inspector.Bottom, Tolerance);
            Assert.Equal(areas.Panel.Bounds.Height, inspector.Height + gap + tabs.Height, Tolerance);
            Assert.Equal(gap, tabs.X - tree.Right, Tolerance);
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

            PointerInput.Drag(window, start, start + new Point(distance, 0));

            Assert.Equal(expected, split.Ratio, 0.01);
            Assert.Equal(cells * split.Ratio, tree.Bounds.Width, Tolerance);
            Assert.Equal(cells * (1 - split.Ratio), inspector.Bounds.Width, Tolerance);
        }

        [AvaloniaFact]
        public void Ratio_ManyValues_KeepTheSameGap()
        {
            using var areas = new AreaScreen(0.3);
            areas.Show(OddWidth, OddHeight);
            var gap = Tokens.Get<double>("SplitterSize");

            for (var ratio = 0.1; ratio < 0.9; ratio += 0.0137)
            {
                areas.Root.Ratio = ratio;
                areas.Inner.Ratio = ratio;
                Dispatcher.UIThread.RunJobs();

                var tree = areas.HostOf(areas.Tree).Bounds;
                var inspector = areas.HostOf(areas.Inspector).Bounds;
                var tabs = areas.HostOf(areas.Tabs).Bounds;
                Assert.Equal(gap, inspector.X - tree.Right, 0.001);
                Assert.Equal(gap, tabs.Y - inspector.Bottom, 0.001);
                Assert.Equal(OddWidth, inspector.Right, 0.001);
                Assert.Equal(OddHeight, tabs.Bottom, 0.001);
            }
        }

        [AvaloniaFact]
        public void Tab_AfterASwapOfTheInnerSplit_FollowsTheReadingOrder()
        {
            using var areas = ShowWithContent(() => new Button());
            areas.Areas.SwapAreas(areas.Inner);
            Dispatcher.UIThread.RunJobs();
            areas.HostOf(areas.Tree).Child!.Focus();

            foreach (var leaf in new[] { areas.Tabs, areas.Inspector })
            {
                areas.Window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
                Dispatcher.UIThread.RunJobs();

                Assert.Same(areas.HostOf(leaf).Child, areas.Window.FocusManager!.GetFocusedElement());
            }
        }

        [AvaloniaFact]
        public void Press_OnAnEdgeUnderAContentWiderThanItsArea_HitsTheEdge()
        {
            using var areas = ShowWithContent(() => new Border { Width = 2 * WindowWidth, Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Left });
            var edge = areas.EdgeOf(areas.Root);

            var hit = Assert.IsAssignableFrom<Visual>(areas.Window.InputHitTest(PointerInput.CenterOf(areas.Window, edge)));

            Assert.Contains(edge, hit.GetSelfAndVisualAncestors());
        }

        [AvaloniaFact]
        public void Drag_FarPastBothEndsAndBack_TheEdgeFollowsThePointer()
        {
            using var areas = ShowWithPointer();
            var window = areas.Window;
            var edge = areas.EdgeOf(areas.Root);
            var start = PointerInput.CenterOf(window, edge);
            var end = start + new Point(LineOffset, 0);

            PointerInput.Drag(window, start, start.WithX(-WindowWidth), start.WithX(2 * WindowWidth), end);

            Assert.Equal(end.X, PointerInput.CenterOf(window, edge).X, Tolerance);
        }

        [AvaloniaFact]
        public void Drag_InManySteps_TheEdgeFollowsThePointer()
        {
            using var areas = ShowWithPointer();
            var window = areas.Window;
            var edge = areas.EdgeOf(areas.Root);
            var start = PointerInput.CenterOf(window, edge);

            window.MouseDown(start, MouseButton.Left);
            for (var step = 1; step <= 50; step++)
            {
                window.MouseMove(start + new Point(step * 3, 0), RawInputModifiers.LeftMouseButton);
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(start.X + step * 3, PointerInput.CenterOf(window, edge).X, Tolerance);
            }

            window.MouseUp(start + new Point(150, 0), MouseButton.Left);
        }

        [AvaloniaTheory]
        [InlineData(true)]
        [InlineData(false)]
        public void Drag_CancelledByEscapeOrARightPress_GivesBackTheRatio(bool byEscape)
        {
            using var areas = ShowWithPointer();
            var window = areas.Window;
            var start = PointerInput.CenterOf(window, areas.EdgeOf(areas.Root));
            var end = start + new Point(LineOffset, 0);
            var ratio = areas.Root.Ratio;

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.NotEqual(ratio, areas.Root.Ratio);

            if (byEscape)
            {
                window.KeyPress(Key.Escape, RawInputModifiers.LeftMouseButton, PhysicalKey.Escape, null);
            }
            else
            {
                window.MouseDown(end, MouseButton.Right, RawInputModifiers.LeftMouseButton);
                window.MouseUp(end, MouseButton.Right, RawInputModifiers.LeftMouseButton);
            }

            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ratio, areas.Root.Ratio);

            window.MouseMove(end + new Point(LineOffset, 0), RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            window.MouseUp(end, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(ratio, areas.Root.Ratio);
            Assert.Null(areas.Panel.OpenMenuOf(areas.EdgeOf(areas.Root)));

            PointerInput.Drag(window, start, end);
            Assert.NotEqual(ratio, areas.Root.Ratio);
        }

        [AvaloniaFact]
        public void Move_OverAnEdge_ShowsTheHintsOfTheEdge()
        {
            using var areas = ShowWithPointer();
            var window = areas.Window;

            window.MouseMove(PointerInput.CenterOf(window, areas.EdgeOf(areas.Root)));
            Dispatcher.UIThread.RunJobs();

            Assert.Same(GridSplitterEdge.IdleHints, KeyHintPointer.GetContent(window)?.Hints);
        }

        [AvaloniaFact]
        public void Drag_AnEdge_ShowsTheCancelHintsUntilTheRelease()
        {
            using var areas = ShowWithPointer();
            var window = areas.Window;
            var start = PointerInput.CenterOf(window, areas.EdgeOf(areas.Root));
            var end = start + new Point(LineOffset, 0);

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(end, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.Same(GridSplitterEdge.DraggingHints, KeyHintPointer.GetContent(window)?.Hints);

            window.MouseUp(end, MouseButton.Left);
            window.MouseMove(end);
            Dispatcher.UIThread.RunJobs();
            Assert.Same(GridSplitterEdge.IdleHints, KeyHintPointer.GetContent(window)?.Hints);
        }

        private static readonly KeyGesture MaximizeKey = new(Key.Space, KeyModifiers.Control);

        private static string[]? WordsOf(AreaScreen shown) => KeyHintPointer.GetContent(shown.Window)?.Hints.Select(hint => hint.Words).ToArray();

        private static void MoveOver(AreaScreen shown, Control control)
        {
            PointerInput.Move(shown.Window, PointerInput.CenterOf(shown.Window, control));
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Move_OverTheEmptyPartOfAnArea_ShowsTheAreaHints()
        {
            using var shown = ShowWithContent(() => new Border { Background = Brushes.Transparent });
            shown.Panel.MaximizeGesture = MaximizeKey;
            var content = ContentOf(shown, shown.Inspector);

            MoveOver(shown, content);

            Assert.Equal(new[] { "area menu", "maximize" }, WordsOf(shown));
            Assert.Same(KeyHintSource.GetHints(shown.HostOf(shown.Tree)), KeyHintSource.GetHints(shown.HostOf(shown.Inspector)));
            shown.RightClick(content);
            var menu = Assert.IsType<ContextMenu>(shown.Panel.OpenMenuOf(shown.HostOf(shown.Inspector)));
            menu.Close();
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Hints_AChangedMaximizeKey_ShowsTheNewKey()
        {
            using var shown = ShowWithContent(() => new Border { Background = Brushes.Transparent });
            MoveOver(shown, ContentOf(shown, shown.Inspector));
            Assert.Equal(new[] { "area menu" }, WordsOf(shown));

            shown.Panel.MaximizeGesture = MaximizeKey;
            Dispatcher.UIThread.RunJobs();

            var maximize = KeyHintPointer.GetContent(shown.Window)!.Hints.Single(hint => hint.Words == "maximize");
            Assert.Equal(new[] { KeyGestureToTextConverter.TextOf(MaximizeKey) }, maximize.Keys);
        }

        [AvaloniaFact]
        public void Move_OverAControlWithHintsInAnArea_ShowsItsOwnHints()
        {
            var own = new[] { new KeyHint(ValueKeyHints.Click, "own") };
            using var shown = ShowWithContent(() =>
            {
                var content = new Border { Background = Brushes.Transparent };
                KeyHintSource.SetHints(content, own);
                return content;
            });

            MoveOver(shown, ContentOf(shown, shown.Inspector));

            Assert.Same(own, KeyHintPointer.GetContent(shown.Window)?.Hints);
        }

        [AvaloniaFact]
        public void Move_OverATextBoxInAnArea_ShowsNoHints()
        {
            using var shown = ShowWithContent(() => new Border { Background = Brushes.Transparent, Child = new TextBox() });
            var text = Assert.IsType<TextBox>(ContentOf(shown, shown.Inspector).Child);

            MoveOver(shown, text);

            Assert.Null(KeyHintPointer.GetContent(shown.Window));
        }

        [AvaloniaFact]
        public void Move_OverAControlWithItsOwnMenuInAnArea_ShowsNoHints()
        {
            using var shown = ShowWithContent(() =>
            {
                var own = new Border { Background = Brushes.Transparent };
                ContextMenuOpener.Attach(own, () => new ContextMenu { ItemsSource = new[] { new MenuItem { Header = "own" } } });
                return new Border { Background = Brushes.Transparent, Child = own };
            });
            var own = Assert.IsType<Border>(ContentOf(shown, shown.Inspector).Child);

            MoveOver(shown, own);

            Assert.Null(KeyHintPointer.GetContent(shown.Window));
            shown.RightClick(own);
            Assert.Null(shown.Panel.OpenMenuOf(shown.HostOf(shown.Inspector)));
            Assert.True(own.ContextMenu!.IsOpen);
            own.ContextMenu.Close();
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Move_OverADragValueInEditInAnArea_ShowsItsEditingHints()
        {
            using var shown = ShowWithContent(() => new Border { Background = Brushes.Transparent, Child = new DragValue { Width = 200, Height = 30 } });
            var drag = Assert.IsType<DragValue>(ContentOf(shown, shown.Inspector).Child);
            drag.IsEditing = true;
            Dispatcher.UIThread.RunJobs();

            MoveOver(shown, Parts.Find<TextBox>(drag, "PART_TextBox"));

            Assert.Same(ValueKeyHints.For(ValueKeyHintKind.Decimal, ValueKeyHintState.Editing), KeyHintPointer.GetContent(shown.Window)?.Hints);
        }

        [AvaloniaFact]
        public void Escape_AfterTheDrag_KeepsTheRatio()
        {
            using var areas = ShowWithPointer();
            var window = areas.Window;
            var start = PointerInput.CenterOf(window, areas.EdgeOf(areas.Root));
            PointerInput.Drag(window, start, start + new Point(LineOffset, 0));
            var ratio = areas.Root.Ratio;

            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            Dispatcher.UIThread.RunJobs();

            Assert.NotEqual(0.3, ratio, 0.01);
            Assert.Equal(ratio, areas.Root.Ratio);
        }

        // Until the next layout pass the edge stays in its place, so each distance starts at that place.
        [AvaloniaFact]
        public void Drag_ManyStepsBetweenTwoLayoutPasses_TheEdgeTakesTheLastStep()
        {
            using var areas = ShowWithPointer();
            var edge = areas.EdgeOf(areas.Root);
            var start = edge.Bounds.X;

            edge.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragStartedEvent });
            for (var step = 1; step <= 10; step++)
            {
                edge.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = new Vector(step * 4, 0) });
            }

            Assert.Equal(start, edge.Bounds.X);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(start + LineOffset, edge.Bounds.X, Tolerance);
        }

        [AvaloniaFact]
        public void Drag_TheEdgeOfAStackedSplitFarDown_StopsAtTheLeastHeightOfTheLowerArea()
        {
            using var areas = ShowWithLeastHeight();
            var window = areas.Window;
            var start = PointerInput.CenterOf(window, areas.EdgeOf(areas.Inner));
            var end = new Point(start.X, WindowHeight - 1);

            PointerInput.Drag(window, start, end);

            var tabs = areas.HostOf(areas.Tabs).Bounds;
            Assert.True(tabs.Height >= LeastHeight - Tolerance, $"The Tabs are {tabs.Height} high.");
        }

        [AvaloniaFact]
        public void LeastHeight_ANestedStackedSplit_SumsTheTwoAreasAndTheEdge()
        {
            using var areas = ShowWithLeastHeight();
            var edge = Tokens.Get<double>("SplitterSize");

            areas.Root.Direction = SplitDirection.Vertical;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(LeastHeight, areas.Panel.LeastHeightOf(areas.Tree), Tolerance);
            Assert.Equal(2 * LeastHeight + edge, areas.Panel.LeastHeightOf(areas.Inner), Tolerance);

            areas.Root.Ratio = 0.99;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(areas.Panel.Bounds.Height - 2 * LeastHeight - 2 * edge, areas.HostOf(areas.Tree).Bounds.Height, Tolerance);
            Assert.Equal(LeastHeight, areas.HostOf(areas.Inspector).Bounds.Height, Tolerance);
            Assert.Equal(LeastHeight, areas.HostOf(areas.Tabs).Bounds.Height, Tolerance);
        }

        [AvaloniaFact]
        public void LeastHeight_ASideBySideSplit_SetsNoMinHeight()
        {
            using var areas = ShowWithLeastHeight();

            areas.Inner.Direction = SplitDirection.Horizontal;
            Dispatcher.UIThread.RunJobs();

            areas.Root.Ratio = 0.001;
            Dispatcher.UIThread.RunJobs();

            Assert.True(areas.HostOf(areas.Tree).Bounds.Width < LeastHeight, "The least height holds the width.");
            Assert.Equal(areas.Panel.Bounds.Height, areas.HostOf(areas.Tabs).Bounds.Height, Tolerance);
        }

        [AvaloniaFact]
        public void Direction_Changed_TurnsTheEdge()
        {
            using var areas = Show(0.3);
            var inner = areas.Inner;
            var edge = areas.EdgeOf(inner);

            inner.Direction = SplitDirection.Horizontal;
            Dispatcher.UIThread.RunJobs();

            Assert.Same(edge, areas.Panel.EdgeOf(inner));
            Assert.Equal(GridResizeDirection.Columns, edge.ResizeDirection);
            Assert.Equal(Tokens.Get<double>("SplitterSize"), edge.Bounds.Width, Tolerance);
            Assert.Equal(areas.Panel.Bounds.Height, edge.Bounds.Height, Tolerance);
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
        public void RightPress_WhileAnAreaIsMaximized_OpensNoAreaMenu()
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
            Assert.Equal(MenuArea.Title, entry.Header);
            Assert.Equal(MenuArea.EntryId, MenuAnchor.GetId(entry));
            var entries = entry.ItemsSource!.OfType<MenuItem>().ToList();
            Assert.Equal(new object?[] { "Vertical Split", "Horizontal Split", "-", "Toggle Maximize Area", "Close Area" }, entries.Select(entry => entry.Header));
            Assert.Equal(new[] { MenuArea.SplitVerticalId, MenuArea.SplitHorizontalId, MenuArea.MaximizeId, MenuArea.CloseId },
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
            var menu = builder.Build();
            ContextMenuOpener.Attach(content, () => menu);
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
            Assert.Equal(new object?[] { "One", "Two", "-", MenuArea.Title }, items.Select(item => item.Header));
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
            Assert.Equal(new object?[] { "One", "Two", "-", MenuArea.Title }, items.Select(item => item.Header));
            Assert.Single(items, item => MenuAnchor.GetId(item) == MenuArea.EntryId);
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
            Assert.Equal(MenuArea.Title, PopupTitle.GetText(menu));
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
            Assert.Equal(areas.Panel.Bounds.Width * 0.5, hosts[0].Bounds.Width, EdgeTolerance);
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
            Assert.Equal(areas.Areas.Leaves(), children.Take(4).Select(child => Assert.IsType<AreaLeaf>(child.DataContext)));
            Assert.All(children.Skip(4).SkipLast(1), child => Assert.IsType<GridSplitterEdge>(child));
            Assert.Same(areas.Panel.Preview, children.Last());
        }

        // A point in the Inspector, at the offset from its center along X.
        private static Point InInspector(AreaScreen areas, double offset)
        {
            var center = PointerInput.CenterOf(areas.Window, areas.HostOf(areas.Inspector));
            return new Point(center.X + offset, center.Y);
        }

        private static void AssertHitsNoHighlight(AreaScreen areas)
        {
            TestWindow.Render();
            Assert.NotSame(areas.Panel.Preview.Highlight, areas.Window.InputHitTest(InInspector(areas, 0)));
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
            var line = areas.Panel.Preview.Line;
            var offset = LineOffset;
            PointerInput.Move(areas.Window, InInspector(areas, offset));

            StartSplitOfInspector(areas);

            Assert.True(line.IsEffectivelyVisible);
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
            Assert.False(areas.Panel.Preview.Line.IsEffectivelyVisible);
            AssertHitsNoHighlight(areas);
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
            Assert.False(areas.Panel.Preview.Line.IsEffectivelyVisible);
            Assert.False(areas.Panel.Preview.Highlight.IsEffectivelyVisible);
            AssertHitsNoHighlight(areas);
            Assert.Null(areas.Panel.SplitMode);
        }

        [AvaloniaFact]
        public void StartSplit_AnArea_ShowsTheHighlightOverItsHostWithTheTokenBrush()
        {
            using var areas = ShowWithPointer();
            var highlight = areas.Panel.Preview.Highlight;

            StartSplitOfInspector(areas);

            Assert.True(highlight.IsEffectivelyVisible);
            Assert.Equal(areas.HostOf(areas.Inspector).Bounds, highlight.Bounds);
            Assert.Same(Tokens.Get<IBrush>("EntryHoverBrush"), highlight.Background);
            Assert.IsType<AreaSplitMode>(areas.Panel.SplitMode).CancelMode();
        }

        [AvaloniaFact]
        public void StartSplit_SideBySide_TheHighlightTakesThePointerWithTheCursorOfAVerticalEdge()
        {
            using var areas = ShowWithPointer();
            var highlight = areas.Panel.Preview.Highlight;

            StartSplitOfInspector(areas);
            TestWindow.Render();

            Assert.Equal(StandardCursorType.SizeWestEast.ToString(), highlight.Cursor?.ToString());
            Assert.Same(highlight, areas.Window.InputHitTest(InInspector(areas, 0)));
            Assert.IsType<AreaSplitMode>(areas.Panel.SplitMode).CancelMode();
        }

        [AvaloniaFact]
        public void PointerMove_IntoAnotherAreaInTheSplitMode_MovesTheLineAndTheHighlightThere()
        {
            using var areas = ShowWithPointer();
            var inspector = areas.HostOf(areas.Inspector);
            var line = areas.Panel.Preview.Line;
            areas.MoveOver(areas.Tree);
            areas.Panel.StartSplit(areas.Tree, SplitDirection.Horizontal);
            Dispatcher.UIThread.RunJobs();

            PointerInput.Move(areas.Window, InInspector(areas, LineOffset));

            Assert.Same(areas.Inspector, Assert.IsType<AreaSplitMode>(areas.Panel.SplitMode).Area);
            Assert.Equal(inspector.Bounds, areas.Panel.Preview.Highlight.Bounds);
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
            Assert.False(areas.Panel.Preview.Highlight.IsEffectivelyVisible);
            Assert.False(areas.Panel.Preview.Line.IsEffectivelyVisible);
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
            Assert.False(areas.Panel.Preview.Line.IsEffectivelyVisible);
            Assert.Null(areas.Panel.SplitMode);

            PointerInput.Click(areas.Window, InInspector(areas, 0));

            Assert.Same(areas.Inspector, areas.Inner.First);
        }
    }
}
