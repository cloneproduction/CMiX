// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CMiX.UI.Controls;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // An AppIcon takes the Foreground of its parent and has the size IconSize unless it sets its own.
    public class AppIconTests
    {
        [AvaloniaFact]
        public void Foreground_InABorderWithAForeground_TakesThatBrush()
        {
            var brush = new SolidColorBrush(Colors.Red);
            var icon = new AppIcon { IconKey = "Add" };
            var border = new Border { Child = icon };
            TextElement.SetForeground(border, brush);
            TestWindow.Show(border, 100, 100);

            Assert.Same(brush, icon.Foreground);
        }

        [AvaloniaFact]
        public void Foreground_AloneInTheWindow_IsForegroundBrush()
        {
            var icon = new AppIcon { IconKey = "Add" };
            TestWindow.Show(icon, 100, 100);

            var brush = Assert.IsAssignableFrom<ISolidColorBrush>(icon.Foreground);
            Assert.Equal(Tokens.Color("ForegroundBrush"), brush.Color);
        }

        [AvaloniaFact]
        public void Size_NotSet_IsIconSize()
        {
            var icon = new AppIcon { IconKey = "Add" };
            TestWindow.Show(icon, 100, 100);

            Assert.Equal(Tokens.Get<double>("IconSize"), icon.Size);
        }

        [AvaloniaFact]
        public void Size_SetLocally_WinsOverIconSize()
        {
            var icon = new AppIcon { IconKey = "Add", Size = 23 };
            TestWindow.Show(icon, 100, 100);

            Assert.Equal(23, icon.Size);
        }
    }
}
