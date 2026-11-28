// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    public class StackPanelPositionedTests
    {
        [AvaloniaFact]
        public void Show_InTheTheme_IsStitched()
        {
            var top = new Border();
            var panel = new StackPanelPositioned { Children = { top, new Border() } };
            TestWindow.Show(panel, 200, 200);

            Assert.Equal(Tokens.Get<double>("SpacingStitched"), panel.Spacing);
            Assert.True(PositionedControl.GetStitched(panel));
            Assert.True(PositionedControl.GetStitched(top));
        }

        [AvaloniaFact]
        public void Position_AChildThatShowsOrHides_GivesThePositionsAgain()
        {
            var top = new Border();
            var bottom = new Border();
            var panel = new StackPanelPositioned { Children = { top, bottom } };

            bottom.IsVisible = false;
            Assert.Equal(ControlPosition.All, PositionedControl.GetPosition(top));

            bottom.IsVisible = true;
            Assert.Equal(ControlPosition.Top, PositionedControl.GetPosition(top));
            Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(bottom));
        }
    }
}
