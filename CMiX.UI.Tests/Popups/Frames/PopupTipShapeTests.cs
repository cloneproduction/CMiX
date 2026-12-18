// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Placement;
using Xunit;

namespace CMiX.UI.Tests.Popups.Frames
{
    // A tip has a base of 10, a depth of 5 and an overlap of 1.
    public class PopupTipShapeTests
    {
        [Theory]
        [InlineData(PopupSide.Top, 10, 6)]
        [InlineData(PopupSide.Bottom, 10, 6)]
        [InlineData(PopupSide.Left, 6, 10)]
        [InlineData(PopupSide.Right, 6, 10)]
        public void Size_EachEdge_GivesTheBoxOfTheTip(PopupSide edge, double width, double height)
        {
            Assert.Equal(new Size(width, height), PopupTipShape.Of(edge).Size);
        }

        [Theory]
        [InlineData(PopupSide.Top, 0, 5, 5, 0, 10, 5)]
        [InlineData(PopupSide.Bottom, 0, 1, 5, 6, 10, 1)]
        [InlineData(PopupSide.Left, 5, 0, 0, 5, 5, 10)]
        [InlineData(PopupSide.Right, 1, 0, 6, 5, 1, 10)]
        public void Outline_EachEdge_GivesTheBaseEndsAndThePoint(PopupSide edge, double x0, double y0, double x1, double y1, double x2, double y2)
        {
            Assert.Equal(new[] { new Point(x0, y0), new Point(x1, y1), new Point(x2, y2) }, PopupTipShape.Of(edge).Outline());
        }

        [Theory]
        [InlineData(PopupSide.Top, 0, 6, 10, 6)]
        [InlineData(PopupSide.Bottom, 0, 0, 10, 0)]
        [InlineData(PopupSide.Left, 6, 0, 6, 10)]
        [InlineData(PopupSide.Right, 0, 0, 0, 10)]
        public void Cover_EachEdge_GivesTheLineOnTheCardSide(PopupSide edge, double startX, double startY, double endX, double endY)
        {
            var shape = PopupTipShape.Of(edge);

            Assert.Equal(new Point(startX, startY), shape.Cover);
            Assert.Equal(new Point(endX, endY), shape.CoverEnd);
        }

        [AvaloniaTheory]
        [InlineData(PopupSide.Top, HorizontalAlignment.Left, VerticalAlignment.Top, 20, -5, 0, 0)]
        [InlineData(PopupSide.Bottom, HorizontalAlignment.Left, VerticalAlignment.Bottom, 20, 0, 0, -5)]
        [InlineData(PopupSide.Left, HorizontalAlignment.Left, VerticalAlignment.Top, -5, 20, 0, 0)]
        [InlineData(PopupSide.Right, HorizontalAlignment.Right, VerticalAlignment.Top, 0, 20, -5, 0)]
        public void Place_EachEdge_PutsTheTipOutsideTheEdge(
            PopupSide edge, HorizontalAlignment horizontal, VerticalAlignment vertical, double left, double top, double right, double bottom)
        {
            var tip = new PopupTip();

            PopupTipShape.Of(edge).Place(tip, 20);

            Assert.Equal(horizontal, tip.HorizontalAlignment);
            Assert.Equal(vertical, tip.VerticalAlignment);
            Assert.Equal(new Thickness(left, top, right, bottom), tip.Margin);
        }
    }
}
