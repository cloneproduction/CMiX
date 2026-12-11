// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using CMiX.UI.Controls.ColorPicker;
using Xunit;

namespace CMiX.UI.Tests.Controls.ColorPicker
{
    // The brush of a hex text, and the hex text of a brush.
    public class HexToBrushConverterTests
    {
        [Theory]
        [InlineData("#FFFFFFFF")]
        [InlineData("#FF000000")]
        [InlineData("#80FF0000")]
        public void ConvertBack_ABrushOfANamedOrPlainColor_GivesTheHexText(string hex)
        {
            var brush = new ImmutableSolidColorBrush(Color.Parse(hex));

            var text = new HexToBrushConverter().ConvertBack(brush, typeof(string), null, CultureInfo.InvariantCulture);

            Assert.Equal(hex, text);
        }

        [AvaloniaFact]
        public void Convert_AHexText_GivesTheBrushOfThatColor()
        {
            var brush = new HexToBrushConverter().Convert("#FFFFFFFF", typeof(IBrush), null, CultureInfo.InvariantCulture);

            Assert.Equal(Colors.White, Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color);
        }
    }
}
