// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.ColorPicker
{
    using Parts = CMiX.UI.Tests.Support.Parts;

    // The popup of the color selector opens under its swatch, joined to it, and above it when there is no room below.
    public class SelectorColorPopupTests
    {
        private static double SpacingStitched => Tokens.Get<double>("SpacingStitched");

        private static Border PanelOf(Popup popup) => Parts.Find<Border>(popup.Child!, "PART_Surface");

        private static (ToggleButton Swatch, Popup Popup) ShowOpenAtTheTop(double width)
        {
            var selector = new SelectorColor
            {
                DataContext = new StringValue(),
                Width = width,
                Height = 40,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(20, 40, 0, 0),
            };
            TestWindow.Show(selector, 1000, 800);
            var swatch = selector.FindControl<ToggleButton>("popupToggle")!;
            var popup = swatch.GetLogicalDescendants().OfType<Popup>().Single();
            swatch.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            return (swatch, popup);
        }

        [AvaloniaFact]
        public void Open_WithRoomBelow_JoinsThePanelUnderTheSwatch()
        {
            var (swatch, popup) = ShowOpenAtTheTop(300);

            var panel = PanelOf(popup).PointToScreen(default);
            Assert.Equal(PopupPlace.UnderButton, PopupAnchoring.GetPlace(popup));
            Assert.Equal(swatch.PointToScreen(default).X, panel.X);
            Assert.Equal(swatch.PointToScreen(new Point(0, swatch.Bounds.Height)).Y + SpacingStitched, panel.Y);
            Assert.Equal(PopupSide.Bottom, PopupAnchoring.GetJoinedSide(popup.Child!));
            Assert.DoesNotContain(TogglePopup.DropdownUpClass, swatch.Classes);
        }

        [AvaloniaFact]
        public void Open_WithNoRoomBelow_JoinsThePanelAboveTheSwatch()
        {
            var (_, _, swatch, popup) = SelectorColorHost.ShowOpen(300, 1000, 1280);

            var panel = PanelOf(popup);
            Assert.Equal(swatch.PointToScreen(default).Y - SpacingStitched, panel.PointToScreen(new Point(0, panel.Bounds.Height)).Y, 0.51);
            Assert.Equal(swatch.PointToScreen(default).X, panel.PointToScreen(default).X);
            Assert.Equal(PopupSide.Top, PopupAnchoring.GetJoinedSide(popup.Child!));
            Assert.Contains(TogglePopup.DropdownUpClass, swatch.Classes);
        }

        // The panel has the width of the picker, also under a swatch that is wider.
        [AvaloniaTheory]
        [InlineData(240)]
        [InlineData(540)]
        [InlineData(900)]
        public void Open_ASwatchOfAnyWidth_GivesThePanelTheWidthOfThePicker(double width)
        {
            var (_, popup) = ShowOpenAtTheTop(width);

            Assert.Equal(226, PanelOf(popup).Bounds.Width);
        }
    }
}
