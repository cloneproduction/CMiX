// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using Xunit;

namespace CMiX.Core.Tests.BaseControls
{
    public class LabelTextTests
    {
        [Theory]
        [InlineData("SizeBy", "Size By")]
        [InlineData("ColorA", "Color A")]
        [InlineData("GlyphCount", "Glyph Count")]
        [InlineData("X", "X")]
        [InlineData("Row0", "Row 0")]
        [InlineData("Vector2", "Vector 2")]
        [InlineData("Seek Frame", "Seek Frame")]
        public void Of_AName_GivesTheLabel(string name, string label)
        {
            Assert.Equal(label, LabelText.Of(name));
        }
    }
}
