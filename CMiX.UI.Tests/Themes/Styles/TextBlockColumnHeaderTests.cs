// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.Styles
{
    // The header cell of a table column is centered in its column.
    public class TextBlockColumnHeaderTests
    {
        [AvaloniaFact]
        public void Show_AHeaderInAWideCell_IsCentered()
        {
            var header = new TextBlock { Text = "Name", Classes = { "columnHeader" } };
            var cell = new Border { Width = 300, Child = header };
            TestWindow.Show(new StackPanel { Children = { cell } }, 600, 200);

            Assert.Equal(HorizontalAlignment.Center, header.HorizontalAlignment);
            Assert.True(header.Bounds.Width < cell.Bounds.Width, "The header fills the cell, the test can not see a center.");
            Assert.Equal((cell.Bounds.Width - header.Bounds.Width) / 2, header.Bounds.X, 3);
        }
    }
}
