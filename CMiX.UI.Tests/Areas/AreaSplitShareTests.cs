// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Areas;
using Xunit;

namespace CMiX.UI.Tests.Areas
{
    public class AreaSplitShareTests
    {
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
    }
}
