// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Panels
{
    // Every icon button at the end of an entry is a box of ControlHeightXS, SpacingIcons from the next.
    public class StackPanelIconsTests
    {
        [AvaloniaFact]
        public void Show_TwoIconButtons_AreBoxesOfTheIconSizeSpacingIconsApart()
        {
            var toggle = new ToggleButton();
            var button = new ButtonIcon { IconKey = "Close" };
            var panel = new StackPanelIcons { Children = { toggle, button } };
            TestWindow.Show(panel, 200, 100);

            var box = Tokens.Get<double>("ControlHeightXS");
            Assert.Equal(new Size(box, box), toggle.Bounds.Size);
            Assert.Equal(new Size(box, box), button.Bounds.Size);
            Assert.Equal(Tokens.Get<double>("SpacingIcons"), button.Bounds.X - toggle.Bounds.Right);
        }
    }
}
