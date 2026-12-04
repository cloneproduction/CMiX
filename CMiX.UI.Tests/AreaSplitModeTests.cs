// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using CMiX.UI.Areas;
using Xunit;

namespace CMiX.UI.Tests
{
    // The split mode of one area: the line follows a point, keeps the least size on both sides, and a commit splits at the line.
    public class AreaSplitModeTests
    {
        private const double Least = 100;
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

            public AreaSplitMode Start(SplitDirection direction) => new(Panel, Leaf, direction, HostBounds, Least);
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
        public void MoveTo_PointsOutsideTheLeastSize_ClampsAtBothEnds()
        {
            var mode = new Scene().Start(SplitDirection.Horizontal);

            mode.MoveTo(new Point(HostBounds.X, 0));
            Assert.Equal(HostBounds.X + Least, mode.Position);

            mode.MoveTo(new Point(HostBounds.Right + Least, 0));
            Assert.Equal(HostBounds.Right - Least, mode.Position);
        }

        [AvaloniaFact]
        public void MoveTo_AnAreaTooSmallForTwoParts_PutsTheLineInTheMiddle()
        {
            var scene = new Scene();
            var mode = new AreaSplitMode(scene.Panel, scene.Leaf, SplitDirection.Horizontal, new Rect(0, 0, Least, Least), Least);

            mode.MoveTo(new Point(10, 10));

            Assert.Equal(0.5, mode.Ratio, 0.0001);
        }

        [AvaloniaFact]
        public void MoveTo_AnotherArea_PutsTheLineInItsBoundsAndMakesItTheTarget()
        {
            var mode = new Scene().Start(SplitDirection.Horizontal);
            var other = new AreaLeaf("Tabs");
            var otherBounds = new Rect(700, 50, 400, 400);

            mode.MoveTo(other, otherBounds, new Point(1000, 999));

            Assert.Same(other, mode.Area);
            Assert.Equal(otherBounds, mode.Bounds);
            Assert.Equal(1000, mode.Position);
            Assert.Equal(0.75, mode.Ratio, 0.0001);
        }

        [AvaloniaFact]
        public void MoveTo_AnotherAreaAtAPointOutsideTheLeastSize_ClampsInItsBounds()
        {
            var mode = new Scene().Start(SplitDirection.Vertical);
            var other = new AreaLeaf("Tabs");
            var otherBounds = new Rect(100, 500, 600, 300);

            mode.MoveTo(other, otherBounds, new Point(0, 0));

            Assert.Equal(otherBounds.Y + Least, mode.Position);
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
