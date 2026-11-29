// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using CMiX.UI.Controls.Number;
using Xunit;

namespace CMiX.UI.Tests
{
    public class ValueTextTests
    {
        private static CultureInfo CommaCulture()
        {
            var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            culture.NumberFormat.NumberDecimalSeparator = ",";
            culture.NumberFormat.NumberGroupSeparator = ".";
            return culture;
        }

        private static void WithCulture(CultureInfo culture, System.Action action)
        {
            var before = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = culture;
            try
            {
                action();
            }
            finally
            {
                CultureInfo.CurrentCulture = before;
            }
        }

        [Theory]
        [InlineData("1.5")]
        [InlineData("1,5")]
        public void TryParse_CommaCulture_ReadsThePointAndTheComma(string text)
        {
            WithCulture(CommaCulture(), () =>
            {
                Assert.True(ValueText.TryParse(text, out double value));
                Assert.Equal(1.5, value);
            });
        }

        [Theory]
        [InlineData("NaN")]
        [InlineData("Infinity")]
        [InlineData("")]
        [InlineData(null)]
        public void TryParse_NotAFiniteNumber_ReturnsFalse(string? text)
        {
            Assert.False(ValueText.TryParse(text, out _));
        }

        [Fact]
        public void FormatDisplay_Double_GivesThreeDecimals()
        {
            WithCulture(CultureInfo.InvariantCulture, () => Assert.Equal("1.235", ValueText.FormatDisplay(1.23456)));
        }

        [Fact]
        public void FormatDisplay_DoubleInACommaCulture_UsesTheCommaAndNoGroupSeparator()
        {
            WithCulture(CommaCulture(), () => Assert.Equal("1234,500", ValueText.FormatDisplay(1234.5)));
        }

        [Fact]
        public void FormatDisplayInteger_Fraction_GivesTheWholeNumber()
        {
            WithCulture(CultureInfo.InvariantCulture, () => Assert.Equal("-42", ValueText.FormatDisplayInteger(-42.4)));
        }

        [Fact]
        public void Format_Double_GivesTheInvariantRoundTripText()
        {
            WithCulture(CommaCulture(), () => Assert.Equal("1.5", ValueText.Format(1.5)));
        }
    }
}
