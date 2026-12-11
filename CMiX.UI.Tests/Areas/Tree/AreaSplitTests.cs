// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Areas.Tree;
using Xunit;

namespace CMiX.UI.Tests.Areas.Tree
{
    public class AreaSplitTests
    {
        [Theory]
        [InlineData(0, false)]
        [InlineData(0.4, true)]
        [InlineData(1, false)]
        public void IsShare_AValue_IsTrueBetweenZeroAndOne(double value, bool expected)
        {
            Assert.Equal(expected, AreaSplit.IsShare(value));
        }
    }
}
