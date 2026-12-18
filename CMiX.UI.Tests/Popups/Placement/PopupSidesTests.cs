// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Popups.Placement;
using Xunit;

namespace CMiX.UI.Tests.Popups.Placement
{
    public class PopupSidesTests
    {
        [Theory]
        [InlineData(PopupSide.Top, PopupSide.Bottom)]
        [InlineData(PopupSide.Bottom, PopupSide.Top)]
        [InlineData(PopupSide.Left, PopupSide.Right)]
        [InlineData(PopupSide.Right, PopupSide.Left)]
        public void Opposite_EachSide_GivesTheSideAcrossTheAnchor(PopupSide side, PopupSide opposite)
        {
            Assert.Equal(opposite, side.Opposite());
        }

        [Theory]
        [InlineData(PopupSide.Top, true)]
        [InlineData(PopupSide.Bottom, true)]
        [InlineData(PopupSide.Left, false)]
        [InlineData(PopupSide.Right, false)]
        public void IsVertical_EachSide_IsTrueOnlyForTopAndBottom(PopupSide side, bool vertical)
        {
            Assert.Equal(vertical, side.IsVertical());
        }
    }
}
