// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Texts
{
    // TextOutlinedCount is the look of the count at the bottom right of an icon.
    public class TextOutlinedCountTests
    {
        [AvaloniaFact]
        public void Theme_Applied_HasTheBadgeTokens()
        {
            var count = new TextOutlined { Theme = Tokens.Theme("TextOutlinedCount"), Text = "3" };
            TestWindow.Show(count, 100, 100);

            Assert.Equal(HorizontalAlignment.Right, count.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Bottom, count.VerticalAlignment);
            Assert.Equal(Tokens.Get<Thickness>("BadgeCountOffset"), count.Margin);
            Assert.Equal(Tokens.Get<double>("FontSizeXS"), count.FontSize);
            Assert.Equal(Tokens.Get<double>("BadgeCountOutline"), count.OutlineThickness);
            Assert.Equal(Tokens.Color("ActiveForegroundBrush"), ((ISolidColorBrush)count.Foreground!).Color);
        }
    }
}
