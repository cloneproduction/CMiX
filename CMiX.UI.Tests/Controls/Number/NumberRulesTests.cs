// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Controls.Number;
using Xunit;

namespace CMiX.UI.Tests.Controls.Number
{
    public class NumberRulesTests
    {
        [Theory]
        [InlineData(2.7, 3)]
        [InlineData(2.2, 2)]
        [InlineData(2.5, 3)]
        [InlineData(-2.5, -3)]
        public void ToInteger_Fraction_GivesTheNearestWholeNumberAwayFromZero(double value, double expected)
        {
            Assert.Equal(expected, NumberRules.ToInteger(value));
        }
    }
}
