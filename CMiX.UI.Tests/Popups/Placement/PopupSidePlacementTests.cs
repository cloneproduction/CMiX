// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.UI.Popups.Placement;
using Xunit;

namespace CMiX.UI.Tests.Popups.Placement
{
    public class PopupSidePlacementTests
    {
        // An anchor from (300, 200) to (400, 240) in bounds from (0, 0) to (1000, 800), with a gap of 8 and a margin of 10.
        private static readonly PlacementRequest Request = new(
            new Rect(300, 200, 100, 40), new Size(120, 60), new Rect(0, 0, 1000, 800), PopupSide.Bottom, Gap: 8, Margin: 10);

        [Theory]
        [InlineData(PopupSide.Top, 182)]
        [InlineData(PopupSide.Bottom, 542)]
        [InlineData(PopupSide.Left, 282)]
        [InlineData(PopupSide.Right, 582)]
        public void Room_EachSide_GivesTheSpaceFromTheGapToTheMargin(PopupSide side, double room)
        {
            Assert.Equal(room, PopupSidePlacement.Of(side).Room(Request));
        }

        [Theory]
        [InlineData(PopupSide.Top, 142)]
        [InlineData(PopupSide.Bottom, 248)]
        [InlineData(PopupSide.Left, 242)]
        [InlineData(PopupSide.Right, 408)]
        public void CardStart_EachSide_GivesTheStartOfTheCardAcrossTheAnchor(PopupSide side, double start)
        {
            Assert.Equal(start, PopupSidePlacement.Of(side).CardStart(Request, 50));
        }
    }
}
