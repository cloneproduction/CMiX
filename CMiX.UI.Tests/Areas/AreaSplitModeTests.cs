// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using CMiX.UI.Areas;
using Xunit;

namespace CMiX.UI.Tests.Areas
{
    // The split mode of one area: the line follows a point inside the bounds of the area, and a commit splits at the line.
    public class AreaSplitModeTests
    {
        private const double Outside = 100;
        private const double LeastHeight = 40;
        private static readonly Rect HostBounds = new(100, 50, 600, 400);

        private sealed class Scene
        {
            public AreaLeaf Leaf { get; } = new("Inspector");

            public AreaTree Tree { get; }

            public PanelAreas Panel { get; }

            public Scene()
            {
                Tree = new AreaTree(Leaf);
                Panel = new PanelAreas { Tree = Tree };
            }

            public AreaSplitMode Start(SplitDirection direction) => new(Panel, Leaf, direction, HostBounds, 0);

            public AreaSplitMode StartTopToBottom(double leastHeight) => new(Panel, Leaf, SplitDirection.Vertical, HostBounds, leastHeight);
        }

        [AvaloniaFact]
        public void MoveTo_APointSideBySide_GivesTheRatioOfItsX()
        {
            var mode = new Scene().Start(SplitDirection.Horizontal);

            mode.MoveTo(new Point(250, 999));

            Assert.Equal(250, mode.Position);
            Assert.Equal(0.25, mode.Ratio, 0.0001);
        }

        [AvaloniaFact]
        public void MoveTo_APointTopToBottom_GivesTheRatioOfItsY()
        {
            var mode = new Scene().Start(SplitDirection.Vertical);

            mode.MoveTo(new Point(999, 250));

            Assert.Equal(250, mode.Position);
            Assert.Equal(0.5, mode.Ratio, 0.0001);
        }

        [AvaloniaFact]
        public void MoveTo_PointsOutsideTheArea_ClampsAtBothEdges()
        {
            var mode = new Scene().Start(SplitDirection.Horizontal);

            mode.MoveTo(new Point(HostBounds.X - Outside, 0));
            Assert.Equal(HostBounds.X, mode.Position);

            mode.MoveTo(new Point(HostBounds.Right + Outside, 0));
            Assert.Equal(HostBounds.Right, mode.Position);
        }

        [AvaloniaFact]
        public void CommitMode_WithTheLineOnAnEdge_SplitsNothing()
        {
            var scene = new Scene();
            var mode = scene.Start(SplitDirection.Horizontal);
            mode.MoveTo(new Point(HostBounds.X - Outside, 0));

            mode.CommitMode();

            Assert.Same(scene.Leaf, scene.Tree.Root);
        }

        [AvaloniaFact]
        public void MoveTo_AnotherArea_PutsTheLineInItsBoundsAndMakesItTheTarget()
        {
            var mode = new Scene().Start(SplitDirection.Horizontal);
            var other = new AreaLeaf("Tabs");
            var otherBounds = new Rect(700, 50, 400, 400);

            mode.MoveTo(other, otherBounds, 0, new Point(1000, 999));

            Assert.Same(other, mode.Area);
            Assert.Equal(otherBounds, mode.Bounds);
            Assert.Equal(1000, mode.Position);
            Assert.Equal(0.75, mode.Ratio, 0.0001);
        }

        [AvaloniaFact]
        public void MoveTo_AnotherAreaAtAPointOutsideIt_ClampsInItsBounds()
        {
            var mode = new Scene().Start(SplitDirection.Vertical);
            var other = new AreaLeaf("Tabs");
            var otherBounds = new Rect(100, 500, 600, 300);

            mode.MoveTo(other, otherBounds, 0, new Point(0, 0));

            Assert.Equal(otherBounds.Y, mode.Position);
        }

        [AvaloniaFact]
        public void MoveTo_TopToBottomNearTheTopEdge_KeepsTheLeastHeight()
        {
            var mode = new Scene().StartTopToBottom(LeastHeight);

            mode.MoveTo(new Point(0, HostBounds.Y + 1));
            Assert.Equal(HostBounds.Y + LeastHeight, mode.Position);

            mode.MoveTo(new Point(0, HostBounds.Bottom - 1));
            Assert.Equal(HostBounds.Bottom - LeastHeight, mode.Position);
        }

        [AvaloniaFact]
        public void MoveTo_TopToBottomInAnAreaLowerThanTwoLeastHeights_PutsTheLineInTheMiddle()
        {
            var mode = new Scene().StartTopToBottom(HostBounds.Height * 0.6);

            mode.MoveTo(new Point(0, HostBounds.Y + 1));

            Assert.Equal(HostBounds.Center.Y, mode.Position);
        }

        [AvaloniaFact]
        public void CursorType_SideBySide_IsTheCursorOfAVerticalEdge()
        {
            var mode = new Scene().Start(SplitDirection.Horizontal);

            Assert.Equal(StandardCursorType.SizeWestEast, mode.CursorType);
        }

        [AvaloniaFact]
        public void CursorType_TopToBottom_IsTheCursorOfAHorizontalEdge()
        {
            var mode = new Scene().Start(SplitDirection.Vertical);

            Assert.Equal(StandardCursorType.SizeNorthSouth, mode.CursorType);
        }

        [AvaloniaFact]
        public void CommitMode_AfterAMove_SplitsTheTreeAtTheRatioAndEnds()
        {
            var scene = new Scene();
            var mode = scene.Start(SplitDirection.Horizontal);
            mode.MoveTo(new Point(250, 0));

            mode.CommitMode();

            var split = Assert.IsType<AreaSplit>(scene.Tree.Root);
            Assert.Equal(SplitDirection.Horizontal, split.Direction);
            Assert.Equal(0.25, split.Ratio, 0.0001);
            Assert.Same(scene.Leaf, split.First);
            Assert.False(mode.IsInMode);
        }

        [AvaloniaFact]
        public void CancelMode_AfterAMove_KeepsTheTreeAndEnds()
        {
            var scene = new Scene();
            var mode = scene.Start(SplitDirection.Horizontal);
            mode.MoveTo(new Point(250, 0));

            mode.CancelMode();
            mode.CommitMode();

            Assert.Same(scene.Leaf, scene.Tree.Root);
            Assert.False(mode.IsInMode);
        }
    }
}
