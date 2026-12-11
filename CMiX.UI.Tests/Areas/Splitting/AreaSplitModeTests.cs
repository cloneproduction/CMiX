// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Areas;
using CMiX.UI.Areas.Splitting;
using CMiX.UI.Areas.Tree;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Areas.Splitting
{
    // The split mode: the line follows the pointer inside the area under it, and a commit splits that area at the line.
    public class AreaSplitModeTests
    {
        private const double LeastHeight = 40;
        private const double Tolerance = 1;
        private const double RatioTolerance = 0.005;

        // The Tree on the left, the Inspector above the Tabs on the right.
        private static AreaScreen Show()
        {
            var areas = new AreaScreen(0.3);
            areas.Panel.LeafTemplate = new FuncDataTemplate<AreaLeaf>((_, _) => new Panel { Background = Brushes.Transparent });
            areas.Show(900, 600);
            return areas;
        }

        private static AreaSplitMode Start(AreaScreen areas, AreaLeaf leaf, SplitDirection direction)
        {
            areas.Panel.StartSplit(leaf, direction);
            Dispatcher.UIThread.RunJobs();
            return Assert.IsType<AreaSplitMode>(areas.Panel.SplitMode);
        }

        // Moves the pointer to a point of the area: 0 is its left or top edge and 1 is its right or bottom edge.
        private static void MoveIn(AreaScreen areas, AreaLeaf leaf, double x, double y)
        {
            var host = areas.HostOf(leaf);
            PointerInput.Move(areas.Window, host.TranslatePoint(new Point(host.Bounds.Width * x, host.Bounds.Height * y), areas.Window)!.Value);
        }

        private static void SetLeastHeight(AreaScreen areas, AreaLeaf leaf, double height)
        {
            AreaLeastHeight.SetValue(areas.HostOf(leaf).Child!, height);
            Dispatcher.UIThread.RunJobs();
        }

        // The middle of the line on screen.
        private static Point Line(AreaScreen areas)
        {
            Dispatcher.UIThread.RunJobs();
            return areas.Panel.Preview.Line.Bounds.Center;
        }

        private static AreaSplit Commit(AreaScreen areas)
        {
            areas.Panel.SplitMode!.CommitMode();
            Dispatcher.UIThread.RunJobs();
            return Assert.IsType<AreaSplit>(areas.Inner.First);
        }

        private static string? Cursor(AreaScreen areas) => areas.Panel.Preview.Highlight.Cursor?.ToString();

        private static void AssertEnded(AreaScreen areas, AreaSplitMode mode)
        {
            Assert.False(mode.IsInMode);
            Assert.Null(areas.Panel.SplitMode);
            Assert.False(areas.Panel.Preview.IsVisible);
        }

        [AvaloniaFact]
        public void MoveTo_APointSideBySide_GivesTheRatioOfItsX()
        {
            using var areas = Show();
            var bounds = areas.HostOf(areas.Inspector).Bounds;
            Start(areas, areas.Inspector, SplitDirection.Horizontal);

            MoveIn(areas, areas.Inspector, 0.25, 0.9);

            Assert.Equal(bounds.X + bounds.Width * 0.25, Line(areas).X, Tolerance);
            Assert.Equal(0.25, Commit(areas).Ratio, RatioTolerance);
        }

        [AvaloniaFact]
        public void MoveTo_APointTopToBottom_GivesTheRatioOfItsY()
        {
            using var areas = Show();
            var bounds = areas.HostOf(areas.Inspector).Bounds;
            Start(areas, areas.Inspector, SplitDirection.Vertical);

            MoveIn(areas, areas.Inspector, 0.9, 0.25);

            Assert.Equal(bounds.Y + bounds.Height * 0.25, Line(areas).Y, Tolerance);
            Assert.Equal(0.25, Commit(areas).Ratio, RatioTolerance);
        }

        [AvaloniaFact]
        public void Start_WithThePointerOutsideTheArea_ClampsAtBothEdges()
        {
            using var areas = Show();

            MoveIn(areas, areas.Tree, 0.5, 0.5);
            Start(areas, areas.Inspector, SplitDirection.Horizontal);
            Assert.Equal(areas.HostOf(areas.Inspector).Bounds.X, Line(areas).X, Tolerance);

            areas.Panel.SplitMode!.CancelMode();
            MoveIn(areas, areas.Inspector, 0.5, 0.5);
            Start(areas, areas.Tree, SplitDirection.Horizontal);
            Assert.Equal(areas.HostOf(areas.Tree).Bounds.Right, Line(areas).X, Tolerance);
        }

        [AvaloniaFact]
        public void CommitMode_WithTheLineOnAnEdge_SplitsNothing()
        {
            using var areas = Show();
            MoveIn(areas, areas.Tree, 0.5, 0.5);
            var mode = Start(areas, areas.Inspector, SplitDirection.Horizontal);

            mode.CommitMode();

            Assert.Same(areas.Inspector, areas.Inner.First);
            AssertEnded(areas, mode);
        }

        [AvaloniaFact]
        public void MoveTo_AnotherArea_PutsTheLineInItsBoundsAndMakesItTheTarget()
        {
            using var areas = Show();
            var bounds = areas.HostOf(areas.Inspector).Bounds;
            var mode = Start(areas, areas.Tree, SplitDirection.Horizontal);

            MoveIn(areas, areas.Inspector, 0.75, 0.5);

            Assert.Same(areas.Inspector, mode.Area);
            Assert.Equal(new Point(bounds.X + bounds.Width * 0.75, bounds.Center.Y), Line(areas));
            Assert.Equal(bounds, areas.Panel.Preview.Highlight.Bounds);
            Assert.Equal(0.75, Commit(areas).Ratio, RatioTolerance);
        }

        [AvaloniaFact]
        public void MoveTo_AnEdge_KeepsTheAreaAndTheLine()
        {
            using var areas = Show();
            MoveIn(areas, areas.Inspector, 0.75, 0.5);
            var mode = Start(areas, areas.Inspector, SplitDirection.Horizontal);
            var line = Line(areas);

            PointerInput.Move(areas.Window, PointerInput.CenterOf(areas.Window, areas.EdgeOf(areas.Root)));

            Assert.Same(areas.Inspector, mode.Area);
            Assert.Equal(line, Line(areas));
        }

        [AvaloniaFact]
        public void Start_ASecondSplitInAnotherArea_EndsTheFirstAndClampsInItsBounds()
        {
            using var areas = Show();
            MoveIn(areas, areas.Inspector, 0.5, 0.1);
            var first = Start(areas, areas.Inspector, SplitDirection.Vertical);

            var second = Start(areas, areas.Tabs, SplitDirection.Vertical);

            Assert.False(first.IsInMode);
            Assert.True(second.IsInMode);
            Assert.True(areas.Panel.Preview.IsVisible);
            Assert.Equal(areas.HostOf(areas.Tabs).Bounds.Y, Line(areas).Y, Tolerance);
        }

        [AvaloniaFact]
        public void MoveTo_TopToBottomNearTheTopEdge_KeepsTheLeastHeight()
        {
            using var areas = Show();
            SetLeastHeight(areas, areas.Inspector, LeastHeight);
            var bounds = areas.HostOf(areas.Inspector).Bounds;
            Start(areas, areas.Inspector, SplitDirection.Vertical);

            MoveIn(areas, areas.Inspector, 0.5, 0.01);
            Assert.Equal(bounds.Y + LeastHeight, Line(areas).Y, Tolerance);

            MoveIn(areas, areas.Inspector, 0.5, 0.99);
            Assert.Equal(bounds.Bottom - LeastHeight, Line(areas).Y, Tolerance);
        }

        [AvaloniaFact]
        public void MoveTo_TopToBottomInAnAreaLowerThanTwoLeastHeights_PutsTheLineInTheMiddle()
        {
            using var areas = Show();
            SetLeastHeight(areas, areas.Inspector, areas.HostOf(areas.Inspector).Bounds.Height * 0.6);
            Start(areas, areas.Inspector, SplitDirection.Vertical);

            MoveIn(areas, areas.Inspector, 0.5, 0.01);

            Assert.Equal(areas.HostOf(areas.Inspector).Bounds.Center.Y, Line(areas).Y, Tolerance);
        }

        [AvaloniaFact]
        public void Start_SideBySide_ShowsTheCursorOfAVerticalEdge()
        {
            using var areas = Show();

            Start(areas, areas.Inspector, SplitDirection.Horizontal);

            Assert.Equal(StandardCursorType.SizeWestEast.ToString(), Cursor(areas));
        }

        [AvaloniaFact]
        public void Start_TopToBottom_ShowsTheCursorOfAHorizontalEdge()
        {
            using var areas = Show();

            Start(areas, areas.Inspector, SplitDirection.Vertical);

            Assert.Equal(StandardCursorType.SizeNorthSouth.ToString(), Cursor(areas));
        }

        [AvaloniaFact]
        public void CommitMode_AfterAMove_SplitsTheTreeAtTheRatioAndEnds()
        {
            using var areas = Show();
            var mode = Start(areas, areas.Inspector, SplitDirection.Horizontal);
            MoveIn(areas, areas.Inspector, 0.25, 0.5);

            var split = Commit(areas);

            Assert.Equal(SplitDirection.Horizontal, split.Direction);
            Assert.Equal(0.25, split.Ratio, RatioTolerance);
            Assert.Same(areas.Inspector, split.First);
            AssertEnded(areas, mode);
        }

        [AvaloniaFact]
        public void CancelMode_AfterAMove_KeepsTheTreeAndEnds()
        {
            using var areas = Show();
            var mode = Start(areas, areas.Inspector, SplitDirection.Horizontal);
            MoveIn(areas, areas.Inspector, 0.25, 0.5);

            mode.CancelMode();
            mode.CommitMode();

            Assert.Same(areas.Inspector, areas.Inner.First);
            AssertEnded(areas, mode);
        }

        [AvaloniaFact]
        public void Detach_InTheMode_EndsIt()
        {
            using var areas = Show();
            var mode = Start(areas, areas.Inspector, SplitDirection.Horizontal);

            areas.Window.Content = null;
            Dispatcher.UIThread.RunJobs();

            AssertEnded(areas, mode);
        }

        [AvaloniaFact]
        public void Start_OnAMaximizedArea_ShowsEveryAreaAndSplitsThatArea()
        {
            using var areas = Show();
            areas.Areas.MaximizeArea(areas.Inspector);
            Dispatcher.UIThread.RunJobs();

            Start(areas, areas.Inspector, SplitDirection.Horizontal);
            MoveIn(areas, areas.Inspector, 0.25, 0.5);
            var split = Commit(areas);
            Dispatcher.UIThread.RunJobs();

            Assert.Null(areas.Areas.Maximized);
            Assert.Same(areas.Inspector, split.First);
            Assert.All(areas.Areas.Leaves(), leaf => Assert.True(areas.HostOf(leaf).IsEffectivelyVisible));
        }

        [AvaloniaTheory]
        [InlineData(true)]
        [InlineData(false)]
        public void MaximizeArea_InTheMode_EndsIt(bool theAreaOfTheMode)
        {
            using var areas = Show();
            var mode = Start(areas, areas.Inspector, SplitDirection.Horizontal);
            var area = areas.Tabs;
            if (theAreaOfTheMode)
            {
                area = areas.Inspector;
            }

            areas.Areas.MaximizeArea(area);

            AssertEnded(areas, mode);
        }

        [AvaloniaFact]
        public void CloseArea_OfTheMode_EndsIt()
        {
            using var areas = Show();
            var mode = Start(areas, areas.Inspector, SplitDirection.Horizontal);

            areas.Areas.CloseArea(areas.Inspector);

            AssertEnded(areas, mode);
        }
    }
}
