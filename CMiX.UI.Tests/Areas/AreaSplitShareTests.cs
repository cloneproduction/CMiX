// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using CMiX.UI.Areas;
using Xunit;

namespace CMiX.UI.Tests.Areas
{
    public class AreaSplitShareTests
    {
        [Fact]
        public void RatioOf_TwoSizes_GivesTheShareOfTheFirst()
        {
            Assert.Equal(0.25, AreaSplitShare.RatioOf(100, 300));
        }

        [Fact]
        public void RatioOf_ZeroTotal_GivesNull()
        {
            Assert.Null(AreaSplitShare.RatioOf(0, 0));
        }

        [Fact]
        public void RatioOf_OneZeroSize_GivesNull()
        {
            Assert.Null(AreaSplitShare.RatioOf(0, 300));
            Assert.Null(AreaSplitShare.RatioOf(300, 0));
        }

        [Fact]
        public void IsShare_Zero_IsFalse()
        {
            Assert.False(AreaSplitShare.IsShare(0));
        }

        [Fact]
        public void IsShare_One_IsFalse()
        {
            Assert.False(AreaSplitShare.IsShare(1));
        }

        [Fact]
        public void IsShare_InBetween_IsTrue()
        {
            Assert.True(AreaSplitShare.IsShare(0.4));
        }

        [Fact]
        public void FirstLength_Ratio_IsAStarLengthOfTheRatio()
        {
            Assert.Equal(new GridLength(0.3, GridUnitType.Star), AreaSplitShare.FirstLength(0.3));
        }

        [Fact]
        public void SecondLength_Ratio_IsAStarLengthOfTheRest()
        {
            Assert.Equal(new GridLength(1 - 0.3, GridUnitType.Star), AreaSplitShare.SecondLength(0.3));
        }
    }
}
