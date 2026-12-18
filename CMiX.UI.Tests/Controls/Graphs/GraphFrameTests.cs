// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.UI.Controls.Graphs;
using Xunit;

namespace CMiX.UI.Tests.Controls.Graphs
{
    // The frame gives the size of a graph for its aspect and the round corners of a fill at the edge of the graph.
    public class GraphFrameTests
    {
        private static readonly Rect Box = new(0, 0, 400, 200);
        private static readonly CornerRadius Corners = new(4);

        [Fact]
        public void SizeOf_AWidth_GivesTheHeightOfTheAspect()
        {
            var size = GraphFrame.SizeOf(new Size(400, double.PositiveInfinity), GraphFrame.AspectTime);

            Assert.Equal(new Size(400, 200), size);
        }

        [Fact]
        public void SizeOf_NoWidth_TakesTheWidthFromTheHeight()
        {
            var size = GraphFrame.SizeOf(new Size(double.PositiveInfinity, 100), GraphFrame.AspectTime);

            Assert.Equal(new Size(200, 100), size);
        }

        [Fact]
        public void SizeOf_NoWidthAndNoHeight_IsEmpty()
        {
            var size = GraphFrame.SizeOf(new Size(double.PositiveInfinity, double.PositiveInfinity), GraphFrame.AspectTime);

            Assert.Equal(default, size);
        }

        [Fact]
        public void CornersAt_TheFirstColumnOverTheFullHeight_TakesTheLeftCorners()
        {
            var part = new Rect(0, 0, 100, 200);

            Assert.Equal(new CornerRadius(4, 0, 0, 4), GraphFrame.CornersAt(Corners, 0, 4, part, Box, 0));
        }

        [Fact]
        public void CornersAt_TheLastColumnAtTheBottom_TakesTheBottomRightCornerLessTheInset()
        {
            var part = new Rect(301, 120, 98, 80);

            Assert.Equal(new CornerRadius(0, 0, 3, 0), GraphFrame.CornersAt(Corners, 3, 4, part, Box, 1));
        }

        [Fact]
        public void CornersAt_AMiddleColumn_IsSquare()
        {
            var part = new Rect(100, 0, 100, 200);

            Assert.Equal(new CornerRadius(0), GraphFrame.CornersAt(Corners, 1, 4, part, Box, 0));
        }
    }
}
