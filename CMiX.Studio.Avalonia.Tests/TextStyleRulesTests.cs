// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Views;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    public class TextStyleRulesTests
    {
        [Theory]
        [InlineData(TextStyle.Normal, false, false)]
        [InlineData(TextStyle.Bold, true, false)]
        [InlineData(TextStyle.Italic, false, true)]
        [InlineData(TextStyle.BoldItalic, true, true)]
        public void IsBoldAndIsItalic_EachStyle_ReadTheTwoParts(TextStyle style, bool bold, bool italic)
        {
            Assert.Equal(bold, TextStyleRules.IsBold(style));
            Assert.Equal(italic, TextStyleRules.IsItalic(style));
        }

        [Theory]
        [InlineData(false, false, TextStyle.Normal)]
        [InlineData(true, false, TextStyle.Bold)]
        [InlineData(false, true, TextStyle.Italic)]
        [InlineData(true, true, TextStyle.BoldItalic)]
        public void Combine_EachPair_GivesTheStyle(bool bold, bool italic, TextStyle style)
        {
            Assert.Equal(style, TextStyleRules.Combine(bold, italic));
        }
    }
}
