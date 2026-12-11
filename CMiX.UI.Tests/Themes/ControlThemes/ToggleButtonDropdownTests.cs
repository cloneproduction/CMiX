// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Threading;
using CMiX.UI.Popups.Input;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes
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
        public void Check_AToggleWithTheDropdownUpClass_KeepsOnlyTheBottomCornersWhileChecked()
        {
            var toggle = new ToggleButton { Content = "Open", Width = 120 };
            toggle.Classes.Add(TogglePopup.DropdownClass);
            toggle.Classes.Add(TogglePopup.DropdownUpClass);
            TestWindow.Show(toggle);
            Assert.Equal(CornerSide.All, Border(toggle).Corners);

            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(CornerSide.Bottom, Border(toggle).Corners);
        }

        [AvaloniaFact]
        public void Check_AColorSwatchWithTheDropdownUpClass_KeepsOnlyTheBottomCornersWhileChecked()
        {
            var swatch = new ToggleButton { Theme = Tokens.Theme("ToggleButtonColor"), Width = 120 };
            swatch.Classes.Add(TogglePopup.DropdownClass);
            swatch.Classes.Add(TogglePopup.DropdownUpClass);
            TestWindow.Show(swatch);

            swatch.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(CornerSide.BottomStart, Parts.Find<BorderPositioned>(swatch, "mask").Corners);
            Assert.Equal(CornerSide.BottomEnd, Parts.Find<BorderPositioned>(swatch, "checker").Corners);
            Assert.Equal(CornerSide.BottomEnd, Parts.Find<BorderPositioned>(swatch, "borderAlpha").Corners);
            Assert.Equal(CornerSide.Bottom, Parts.Find<BorderPositioned>(swatch, "outline").Corners);
        }

        [AvaloniaTheory]
        [InlineData("ComboBox")]
        [InlineData("ComboBoxWithButton")]
        public void Open_AComboBoxWithNoRoomBelow_GivesItsToggleTheDropdownUpClassAndOnlyTheBottomCorners(string themeKey)
        {
            // The headless screen is 1280 high. The box is near its bottom, so the list opens above it.
            var combo = new ComboBox
            {
                ItemsSource = new[] { "A", "B" }, Width = 120,
                VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(40, 1220, 0, 0),
            };
            if (themeKey != "ComboBox")
                combo.Theme = Tokens.Theme(themeKey);
            TestWindow.Show(combo, 400, 1280);

            var toggle = Parts.Find<ToggleButton>(combo, "toggle");
            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Contains(TogglePopup.DropdownUpClass, combo.Classes);
            Assert.Equal(CornerSide.Bottom, Border(toggle).Corners);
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
