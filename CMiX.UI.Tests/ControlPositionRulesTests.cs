// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.UI.Converters;
using CMiX.UI.Panels;
using Xunit;

namespace CMiX.UI.Tests
{
    // The corners and the outline edges of a control from its place in a block of joined controls.
    public class ControlPositionRulesTests
    {
        private const double R = 3;
        private const double L = 1;

        [Theory]
        [InlineData(ControlPosition.All, R, R, R, R)]
        [InlineData(ControlPosition.Top, R, R, 0, 0)]
        [InlineData(ControlPosition.Middle, 0, 0, 0, 0)]
        [InlineData(ControlPosition.Bottom, 0, 0, R, R)]
        [InlineData(ControlPosition.Left, R, 0, 0, R)]
        [InlineData(ControlPosition.Right, 0, R, R, 0)]
        [InlineData(ControlPosition.None, 0, 0, 0, 0)]
        public void CornersOf_Alone_IgnoresTheColumn(ControlPosition position, double topLeft, double topRight, double bottomRight, double bottomLeft)
        {
            var corners = ControlPositionRules.CornersOf(position, false, ControlPosition.Middle, R, CornerSide.All);

            Assert.Equal(new CornerRadius(topLeft, topRight, bottomRight, bottomLeft), corners);
        }

        [Theory]
        [InlineData(ControlPosition.All, R, R, R, R)]
        [InlineData(ControlPosition.Top, R, R, 0, 0)]
        [InlineData(ControlPosition.Middle, 0, 0, 0, 0)]
        [InlineData(ControlPosition.Bottom, 0, 0, R, R)]
        [InlineData(ControlPosition.Left, R, 0, 0, R)]
        [InlineData(ControlPosition.Right, 0, R, R, 0)]
        [InlineData(ControlPosition.None, 0, 0, 0, 0)]
        public void CornersOf_StitchedInARow_RoundsTheEndsOfTheRow(ControlPosition position, double topLeft, double topRight, double bottomRight, double bottomLeft)
        {
            var corners = ControlPositionRules.CornersOf(position, true, ControlPosition.All, R, CornerSide.All);

            Assert.Equal(new CornerRadius(topLeft, topRight, bottomRight, bottomLeft), corners);
        }

        [Theory]
        [InlineData(ControlPosition.All, ControlPosition.Top, R, R, R, R)]
        [InlineData(ControlPosition.Top, ControlPosition.Top, R, R, 0, 0)]
        [InlineData(ControlPosition.Middle, ControlPosition.Top, 0, 0, 0, 0)]
        [InlineData(ControlPosition.Bottom, ControlPosition.Top, 0, 0, R, R)]
        [InlineData(ControlPosition.Left, ControlPosition.Top, R, 0, 0, 0)]
        [InlineData(ControlPosition.Right, ControlPosition.Top, 0, R, 0, 0)]
        [InlineData(ControlPosition.None, ControlPosition.Top, 0, 0, 0, 0)]
        [InlineData(ControlPosition.All, ControlPosition.Middle, R, R, R, R)]
        [InlineData(ControlPosition.Top, ControlPosition.Middle, R, R, 0, 0)]
        [InlineData(ControlPosition.Middle, ControlPosition.Middle, 0, 0, 0, 0)]
        [InlineData(ControlPosition.Bottom, ControlPosition.Middle, 0, 0, R, R)]
        [InlineData(ControlPosition.Left, ControlPosition.Middle, 0, 0, 0, 0)]
        [InlineData(ControlPosition.Right, ControlPosition.Middle, 0, 0, 0, 0)]
        [InlineData(ControlPosition.None, ControlPosition.Middle, 0, 0, 0, 0)]
        [InlineData(ControlPosition.All, ControlPosition.Bottom, R, R, R, R)]
        [InlineData(ControlPosition.Top, ControlPosition.Bottom, R, R, 0, 0)]
        [InlineData(ControlPosition.Middle, ControlPosition.Bottom, 0, 0, 0, 0)]
        [InlineData(ControlPosition.Bottom, ControlPosition.Bottom, 0, 0, R, R)]
        [InlineData(ControlPosition.Left, ControlPosition.Bottom, 0, 0, 0, R)]
        [InlineData(ControlPosition.Right, ControlPosition.Bottom, 0, 0, R, 0)]
        [InlineData(ControlPosition.None, ControlPosition.Bottom, 0, 0, 0, 0)]
        public void CornersOf_StitchedInAColumn_RoundsTheCornersOfTheBlock(ControlPosition position, ControlPosition column, double topLeft, double topRight, double bottomRight, double bottomLeft)
        {
            var corners = ControlPositionRules.CornersOf(position, true, column, R, CornerSide.All);

            Assert.Equal(new CornerRadius(topLeft, topRight, bottomRight, bottomLeft), corners);
        }

        [Theory]
        [InlineData(ControlPosition.All, CornerSide.Start, R, 0, 0, R)]
        [InlineData(ControlPosition.All, CornerSide.End, 0, R, R, 0)]
        [InlineData(ControlPosition.Top, CornerSide.Start, R, 0, 0, 0)]
        [InlineData(ControlPosition.Top, CornerSide.End, 0, R, 0, 0)]
        [InlineData(ControlPosition.Middle, CornerSide.Start, 0, 0, 0, 0)]
        [InlineData(ControlPosition.Middle, CornerSide.End, 0, 0, 0, 0)]
        [InlineData(ControlPosition.Bottom, CornerSide.Start, 0, 0, 0, R)]
        [InlineData(ControlPosition.Bottom, CornerSide.End, 0, 0, R, 0)]
        [InlineData(ControlPosition.Left, CornerSide.Start, R, 0, 0, R)]
        [InlineData(ControlPosition.Left, CornerSide.End, 0, 0, 0, 0)]
        [InlineData(ControlPosition.Right, CornerSide.Start, 0, 0, 0, 0)]
        [InlineData(ControlPosition.Right, CornerSide.End, 0, R, R, 0)]
        [InlineData(ControlPosition.None, CornerSide.Start, 0, 0, 0, 0)]
        [InlineData(ControlPosition.None, CornerSide.End, 0, 0, 0, 0)]
        public void CornersOf_OneSide_KeepsOnlyTheCornersOfThatSide(ControlPosition position, CornerSide side, double topLeft, double topRight, double bottomRight, double bottomLeft)
        {
            var corners = ControlPositionRules.CornersOf(position, false, ControlPosition.Middle, R, side);

            Assert.Equal(new CornerRadius(topLeft, topRight, bottomRight, bottomLeft), corners);
        }

        [Theory]
        [InlineData(ControlPosition.Left, ControlPosition.Top, CornerSide.Start, R, 0, 0, 0)]
        [InlineData(ControlPosition.Right, ControlPosition.Top, CornerSide.Start, 0, 0, 0, 0)]
        [InlineData(ControlPosition.Right, ControlPosition.Bottom, CornerSide.End, 0, 0, R, 0)]
        [InlineData(ControlPosition.Left, ControlPosition.Bottom, CornerSide.End, 0, 0, 0, 0)]
        [InlineData(ControlPosition.All, ControlPosition.Bottom, CornerSide.End, 0, R, R, 0)]
        public void CornersOf_OneSideStitchedInAColumn_KeepsOnlyTheCornersOfThatSide(ControlPosition position, ControlPosition column, CornerSide side, double topLeft, double topRight, double bottomRight, double bottomLeft)
        {
            var corners = ControlPositionRules.CornersOf(position, true, column, R, side);

            Assert.Equal(new CornerRadius(topLeft, topRight, bottomRight, bottomLeft), corners);
        }

        [Theory]
        [InlineData(ControlPosition.All, false, ControlPosition.All, R, R, 0, 0)]
        [InlineData(ControlPosition.Top, false, ControlPosition.All, R, R, 0, 0)]
        [InlineData(ControlPosition.Middle, false, ControlPosition.All, 0, 0, 0, 0)]
        [InlineData(ControlPosition.Bottom, false, ControlPosition.All, 0, 0, 0, 0)]
        [InlineData(ControlPosition.Left, false, ControlPosition.All, R, 0, 0, 0)]
        [InlineData(ControlPosition.Right, false, ControlPosition.All, 0, R, 0, 0)]
        [InlineData(ControlPosition.None, false, ControlPosition.All, 0, 0, 0, 0)]
        [InlineData(ControlPosition.Left, true, ControlPosition.Top, R, 0, 0, 0)]
        [InlineData(ControlPosition.Right, true, ControlPosition.Bottom, 0, 0, 0, 0)]
        public void CornersOf_TopSide_KeepsOnlyTheTopCornersOfThePlace(ControlPosition position, bool stitched, ControlPosition column, double topLeft, double topRight, double bottomRight, double bottomLeft)
        {
            var corners = ControlPositionRules.CornersOf(position, stitched, column, R, CornerSide.Top);

            Assert.Equal(new CornerRadius(topLeft, topRight, bottomRight, bottomLeft), corners);
        }

        [Theory]
        [InlineData(CornerSide.Top, 0, CornerSide.Top)]
        [InlineData(CornerSide.Top, 10, CornerSide.Top)]
        public void SideNearEnd_TopSide_KeepsTheTopSide(CornerSide side, double restWidth, CornerSide expected)
        {
            Assert.Equal(expected, ControlPositionRules.SideNearEnd(side, restWidth, R));
        }

        [Theory]
        [InlineData(CornerSide.All, 0, CornerSide.All)]
        [InlineData(CornerSide.All, 10, CornerSide.All)]
        [InlineData(CornerSide.Start, 0, CornerSide.All)]
        [InlineData(CornerSide.Start, R - 0.5, CornerSide.All)]
        [InlineData(CornerSide.Start, R, CornerSide.Start)]
        [InlineData(CornerSide.Start, 10, CornerSide.Start)]
        [InlineData(CornerSide.End, 0, CornerSide.All)]
        [InlineData(CornerSide.End, R - 0.5, CornerSide.All)]
        [InlineData(CornerSide.End, R, CornerSide.End)]
        [InlineData(CornerSide.End, 10, CornerSide.End)]
        public void SideNearEnd_RestWidth_KeepsAllCornersWhenTheRestIsNarrowerThanTheRadius(CornerSide side, double restWidth, CornerSide expected)
        {
            Assert.Equal(expected, ControlPositionRules.SideNearEnd(side, restWidth, R));
        }

        [Theory]
        [InlineData(ControlPosition.All)]
        [InlineData(ControlPosition.Top)]
        [InlineData(ControlPosition.Middle)]
        [InlineData(ControlPosition.Bottom)]
        [InlineData(ControlPosition.Left)]
        [InlineData(ControlPosition.Right)]
        [InlineData(ControlPosition.None)]
        public void EdgesOf_Alone_KeepsTheFullOutline(ControlPosition position)
        {
            var edges = ControlPositionRules.EdgesOf(position, false, ControlPosition.Middle, L);

            Assert.Equal(new Thickness(L), edges);
        }

        [Theory]
        [InlineData(ControlPosition.All, L, L)]
        [InlineData(ControlPosition.Top, L, L)]
        [InlineData(ControlPosition.Middle, L, 0)]
        [InlineData(ControlPosition.Bottom, L, 0)]
        [InlineData(ControlPosition.Left, L, L)]
        [InlineData(ControlPosition.Right, 0, L)]
        [InlineData(ControlPosition.None, 0, L)]
        public void EdgesOf_StitchedInARow_SharesTheInnerEdges(ControlPosition position, double left, double top)
        {
            var edges = ControlPositionRules.EdgesOf(position, true, ControlPosition.All, L);

            Assert.Equal(new Thickness(left, top, L, L), edges);
        }

        [Theory]
        [InlineData(ControlPosition.All, ControlPosition.Top, L, L)]
        [InlineData(ControlPosition.Top, ControlPosition.Top, L, L)]
        [InlineData(ControlPosition.Middle, ControlPosition.Top, L, 0)]
        [InlineData(ControlPosition.Bottom, ControlPosition.Top, L, 0)]
        [InlineData(ControlPosition.Left, ControlPosition.Top, L, L)]
        [InlineData(ControlPosition.Right, ControlPosition.Top, 0, L)]
        [InlineData(ControlPosition.None, ControlPosition.Top, 0, L)]
        [InlineData(ControlPosition.All, ControlPosition.Middle, L, L)]
        [InlineData(ControlPosition.Top, ControlPosition.Middle, L, L)]
        [InlineData(ControlPosition.Middle, ControlPosition.Middle, L, 0)]
        [InlineData(ControlPosition.Bottom, ControlPosition.Middle, L, 0)]
        [InlineData(ControlPosition.Left, ControlPosition.Middle, L, 0)]
        [InlineData(ControlPosition.Right, ControlPosition.Middle, 0, 0)]
        [InlineData(ControlPosition.None, ControlPosition.Middle, 0, 0)]
        [InlineData(ControlPosition.All, ControlPosition.Bottom, L, L)]
        [InlineData(ControlPosition.Top, ControlPosition.Bottom, L, L)]
        [InlineData(ControlPosition.Middle, ControlPosition.Bottom, L, 0)]
        [InlineData(ControlPosition.Bottom, ControlPosition.Bottom, L, 0)]
        [InlineData(ControlPosition.Left, ControlPosition.Bottom, L, 0)]
        [InlineData(ControlPosition.Right, ControlPosition.Bottom, 0, 0)]
        [InlineData(ControlPosition.None, ControlPosition.Bottom, 0, 0)]
        public void EdgesOf_StitchedInAColumn_KeepsTheTopEdgeOfTheFirstRow(ControlPosition position, ControlPosition column, double left, double top)
        {
            var edges = ControlPositionRules.EdgesOf(position, true, column, L);

            Assert.Equal(new Thickness(left, top, L, L), edges);
        }

        [Theory]
        [InlineData(ControlPosition.All, ControlPosition.Left, ControlPosition.None, ControlPosition.Right)]
        [InlineData(ControlPosition.Top, ControlPosition.Left, ControlPosition.None, ControlPosition.Right)]
        [InlineData(ControlPosition.Middle, ControlPosition.Left, ControlPosition.None, ControlPosition.Right)]
        [InlineData(ControlPosition.Bottom, ControlPosition.Left, ControlPosition.None, ControlPosition.Right)]
        [InlineData(ControlPosition.Left, ControlPosition.Left, ControlPosition.None, ControlPosition.None)]
        [InlineData(ControlPosition.Right, ControlPosition.None, ControlPosition.None, ControlPosition.Right)]
        [InlineData(ControlPosition.None, ControlPosition.None, ControlPosition.None, ControlPosition.None)]
        public void PlaceInRow_ThreeControls_KeepOnlyTheOuterSidesOfThePlace(ControlPosition outer, ControlPosition first, ControlPosition middle, ControlPosition last)
        {
            Assert.Equal(first, ControlPositionRules.PlaceInRow(outer, 0, 3));
            Assert.Equal(middle, ControlPositionRules.PlaceInRow(outer, 1, 3));
            Assert.Equal(last, ControlPositionRules.PlaceInRow(outer, 2, 3));
        }

        [Theory]
        [InlineData(ControlPosition.All)]
        [InlineData(ControlPosition.Top)]
        [InlineData(ControlPosition.Middle)]
        [InlineData(ControlPosition.Bottom)]
        [InlineData(ControlPosition.Left)]
        [InlineData(ControlPosition.Right)]
        [InlineData(ControlPosition.None)]
        public void PlaceInRow_OneControl_TakesTheOuterPlace(ControlPosition outer)
        {
            Assert.Equal(outer, ControlPositionRules.PlaceInRow(outer, 0, 1));
        }
    }
}
