// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Panels;
using CMiX.UI.Popups;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The shared style ToggleButton.Dropdown.axaml: an open toggle with an attached dropdown keeps only its top corners.
    public class ToggleButtonDropdownTests
    {
        private static BorderPositioned Border(ToggleButton toggle) => Parts.Find<BorderPositioned>(toggle, "border");

        [AvaloniaFact]
        public void Check_AToggleWithTheDropdownClass_KeepsOnlyTheTopCornersWhileChecked()
        {
            var toggle = new ToggleButton { Content = "Open", Width = 120 };
            toggle.Classes.Add(TogglePopup.DropdownClass);
            TestWindow.Show(toggle);
            Assert.Equal(CornerSide.All, Border(toggle).Corners);

            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(CornerSide.Top, Border(toggle).Corners);

            toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(CornerSide.All, Border(toggle).Corners);
        }

        [AvaloniaFact]
        public void Check_AColorSwatchWithTheDropdownClass_KeepsOnlyTheTopCornersWhileChecked()
        {
            var swatch = new ToggleButton { Theme = Tokens.Theme("ToggleButtonColor"), Width = 120 };
            swatch.Classes.Add(TogglePopup.DropdownClass);
            TestWindow.Show(swatch);

            swatch.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(CornerSide.TopStart, Parts.Find<BorderPositioned>(swatch, "mask").Corners);
            Assert.Equal(CornerSide.TopEnd, Parts.Find<BorderPositioned>(swatch, "checker").Corners);
            Assert.Equal(CornerSide.TopEnd, Parts.Find<BorderPositioned>(swatch, "borderAlpha").Corners);
            Assert.Equal(CornerSide.Top, Parts.Find<BorderPositioned>(swatch, "outline").Corners);
        }

        [AvaloniaFact]
        public void Check_AToggleWithoutTheDropdownClass_KeepsItsFourCorners()
        {
            var toggle = new ToggleButton { Content = "On", Width = 120, IsChecked = true };
            TestWindow.Show(toggle);

            Assert.Equal(CornerSide.All, Border(toggle).Corners);
        }
    }
}
