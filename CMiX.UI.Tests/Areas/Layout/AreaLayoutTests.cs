// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.UI.Areas.Tree;
using CMiX.UI.Areas.Layout;
using Xunit;

namespace CMiX.UI.Tests.Areas.Layout
{
    public class AreaLayoutTests
    {
        private const double EdgeSize = 8;
        private const double LeastHeight = 50;

        // The areas of a split share 900 by 600.
        private static readonly Rect Room = new(10, 20, 900 + EdgeSize, 600 + EdgeSize);

        private readonly AreaLeaf first = new("First");
        private readonly AreaLeaf second = new("Second");
        private readonly AreaLeaf third = new("Third");

        private static AreaLayout Layout() => new(EdgeSize, 1, _ => 0);

        private static AreaLayout LayoutWithLeastHeight() => new(EdgeSize, 1, _ => LeastHeight);

        private static AreaLayout Placed(AreaLayout layout, AreaNode root)
        {
            layout.Place(root, Room);
            return layout;
        }

        private AreaSplit SideBySide(double ratio) => new(SplitDirection.Horizontal, ratio, first, second);

        private AreaSplit Stacked(double ratio) => new(SplitDirection.Vertical, ratio, first, second);

        [Fact]
        public void Place_OneArea_FillsTheRoom()
        {
            var layout = Placed(Layout(), first);

            Assert.Equal(Room, layout.BoundsOf(first));
            Assert.Equal(default, layout.BoundsOf(second));
        }

        [Fact]
        public void Place_SideBySide_PutsTheEdgeBetweenTheAreas()
        {
            var split = SideBySide(0.25);

            var layout = Placed(Layout(), split);

            Assert.Equal(new Rect(10, 20, 225, 608), layout.BoundsOf(first));
            Assert.Equal(new Rect(235, 20, EdgeSize, 608), layout.BoundsOf(split));
            Assert.Equal(new Rect(243, 20, 675, 608), layout.BoundsOf(second));
        }

        [Fact]
        public void Place_Stacked_PutsTheEdgeBetweenTheAreas()
        {
            var split = Stacked(0.25);

            var layout = Placed(Layout(), split);

            Assert.Equal(new Rect(10, 20, 908, 150), layout.BoundsOf(first));
            Assert.Equal(new Rect(10, 170, 908, EdgeSize), layout.BoundsOf(split));
            Assert.Equal(new Rect(10, 178, 908, 450), layout.BoundsOf(second));
        }

        [Fact]
        public void Place_ASplitInASplit_TakesTheRoomOfItsSide()
        {
            var inner = new AreaSplit(SplitDirection.Vertical, 0.5, second, third);
            var root = new AreaSplit(SplitDirection.Horizontal, 0.25, first, inner);

            var layout = Placed(Layout(), root);

            Assert.Equal(new Rect(243, 20, 675, 300), layout.BoundsOf(second));
            Assert.Equal(new Rect(243, 320, 675, EdgeSize), layout.BoundsOf(inner));
            Assert.Equal(new Rect(243, 328, 675, 300), layout.BoundsOf(third));
        }

        [Theory]
        [InlineData(0.01, LeastHeight)]
        [InlineData(0.99, 600 - LeastHeight)]
        public void Place_StackedNearAnEnd_KeepsTheLeastHeight(double ratio, double firstHeight)
        {
            var layout = Placed(LayoutWithLeastHeight(), Stacked(ratio));

            Assert.Equal(firstHeight, layout.BoundsOf(first).Height);
            Assert.Equal(600 - firstHeight, layout.BoundsOf(second).Height);
        }

        [Fact]
        public void Place_SideBySideNearAnEnd_KeepsTheWidthFree()
        {
            var layout = Placed(LayoutWithLeastHeight(), SideBySide(0.01));

            Assert.Equal(9, layout.BoundsOf(first).Width);
        }

        [Fact]
        public void Place_ARoomLowerThanTheLeastHeights_GivesEachAreaItsLeastHeight()
        {
            var layout = LayoutWithLeastHeight();

            layout.Place(Stacked(0.5), new Rect(0, 0, 900, 60));

            Assert.Equal(new Rect(0, 0, 900, LeastHeight), layout.BoundsOf(first));
            Assert.Equal(new Rect(0, LeastHeight + EdgeSize, 900, LeastHeight), layout.BoundsOf(second));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(1.5)]
        public void Place_AnyRatio_PutsTheEdgeOnAWholePixel(double pixelScale)
        {
            var split = SideBySide(0.5);
            var layout = new AreaLayout(EdgeSize, pixelScale, _ => 0);

            for (var ratio = 0.05; ratio < 1; ratio += 0.0137)
            {
                split.Ratio = ratio;
                layout.Place(split, new Rect(0, 0, 903, 601));

                var pixel = layout.BoundsOf(split).X * pixelScale;
                Assert.Equal(Math.Round(pixel), pixel, 0.000001);
                Assert.Equal(EdgeSize, layout.BoundsOf(second).X - layout.BoundsOf(first).Right, 0.000001);
                Assert.Equal(903, layout.BoundsOf(second).Right, 0.000001);
            }
        }

        [Fact]
        public void RatioAt_APointInTheRoom_PutsTheEdgeThere()
        {
            var sideBySide = SideBySide(0.5);
            var stacked = Stacked(0.5);

            Assert.Equal(300.0 / 900, Placed(Layout(), sideBySide).RatioAt(sideBySide, new Point(310, 0)), 0.000001);
            Assert.Equal(150.0 / 600, Placed(Layout(), stacked).RatioAt(stacked, new Point(0, 170)), 0.000001);
        }

        [Theory]
        [InlineData(-5000, 1)]
        [InlineData(5000, 899)]
        public void RatioAt_APointPastAnEnd_KeepsOnePixelOfEachArea(double x, double firstWidth)
        {
            var split = SideBySide(0.5);

            Assert.Equal(firstWidth / 900, Placed(Layout(), split).RatioAt(split, new Point(x, 0)), 0.000001);
        }

        [Theory]
        [InlineData(-5000, LeastHeight)]
        [InlineData(5000, 600 - LeastHeight)]
        public void RatioAt_APointPastAnEndOfAStackedSplit_KeepsTheLeastHeight(double y, double firstHeight)
        {
            var split = Stacked(0.5);

            Assert.Equal(firstHeight / 600, Placed(LayoutWithLeastHeight(), split).RatioAt(split, new Point(0, y)), 0.000001);
        }

        [Fact]
        public void LeastHeightOf_ASplit_SumsStackedAreasAndTakesTheHigherOfTwoSideBySide()
        {
            Assert.Equal(2 * LeastHeight + EdgeSize, LayoutWithLeastHeight().LeastHeightOf(Stacked(0.5)));
            Assert.Equal(LeastHeight, LayoutWithLeastHeight().LeastHeightOf(SideBySide(0.5)));
        }
    }
}
