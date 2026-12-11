// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.ColorMath;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.ColorPicker
{
    // Ctrl and the wheel over a SelectorColor step the HSV value of its color. Hue, saturation and alpha stay.
    public class SelectorColorWheelTests
    {
        // One step of 8 bits, the rounding of the hex string.
        private const double ByteTolerance = 1.0 / 255;

        // The hue of a color of 8 bits moves by a part of a degree.
        private const double HueTolerance = 1.0;

        private sealed record Shown(SelectorColor Selector, StringValue Model, ToggleButton Swatch);

        private static Shown Show(string hex)
        {
            var model = new StringValue { Value = hex };
            var selector = new SelectorColor { DataContext = model, Width = 200, Height = 40 };
            TestWindow.Show(selector, 300, 200);
            return new Shown(selector, model, selector.FindControl<ToggleButton>("popupToggle")!);
        }

        private static void Wheel(Control target, KeyModifiers modifiers, double delta)
        {
            target.RaiseEvent(new PointerWheelEventArgs(
                target, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), TopLevel.GetTopLevel(target)!,
                new Point(10, 10), 0, new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other),
                modifiers, new Vector(0, delta))
            { RoutedEvent = InputElement.PointerWheelChangedEvent });
            Dispatcher.UIThread.RunJobs();
        }

        private static Hsv HsvOf(Color color) => ColorSpace.RgbToHsv(new Rgb(color.R / 255.0, color.G / 255.0, color.B / 255.0));

        [AvaloniaFact]
        public void Wheel_CtrlUp_MakesTheValueOneStepBrighter()
        {
            var shown = Show("#FF804020");
            var before = HsvOf(shown.Selector.SelectedColor);

            Wheel(shown.Swatch, KeyModifiers.Control, 1);

            var after = HsvOf(shown.Selector.SelectedColor);
            Assert.Equal(before.V + SelectorColor.WheelValueStep, after.V, ByteTolerance);
            Assert.Equal(before.H!.Value, after.H!.Value, HueTolerance);
            Assert.Equal(before.S!.Value, after.S!.Value, 0.01);
        }

        [AvaloniaFact]
        public void Wheel_CtrlDown_MakesTheValueOneStepDarker()
        {
            var shown = Show("#FF804020");
            var before = HsvOf(shown.Selector.SelectedColor);

            Wheel(shown.Swatch, KeyModifiers.Control, -1);

            Assert.Equal(before.V - SelectorColor.WheelValueStep, HsvOf(shown.Selector.SelectedColor).V, ByteTolerance);
        }

        [AvaloniaFact]
        public void Wheel_CtrlPastTheEnds_StopsAtZeroAndOne()
        {
            var shown = Show("#FFF0E0D0");
            for (var i = 0; i < 5; i++)
                Wheel(shown.Swatch, KeyModifiers.Control, 1);
            Assert.Equal(1, HsvOf(shown.Selector.SelectedColor).V, ByteTolerance);

            for (var i = 0; i < 30; i++)
                Wheel(shown.Swatch, KeyModifiers.Control, -1);
            Assert.Equal(Color.FromArgb(255, 0, 0, 0), shown.Selector.SelectedColor);
        }

        [AvaloniaFact]
        public void Wheel_CtrlDownToBlackAndBackUp_KeepsTheHueAndTheSaturation()
        {
            var shown = Show("#FF336699");
            var before = HsvOf(shown.Selector.SelectedColor);
            var steps = (int)System.Math.Ceiling(before.V / SelectorColor.WheelValueStep);

            for (var i = 0; i < steps; i++)
                Wheel(shown.Swatch, KeyModifiers.Control, -1);
            Assert.Equal(0, HsvOf(shown.Selector.SelectedColor).V);
            for (var i = 0; i < steps; i++)
                Wheel(shown.Swatch, KeyModifiers.Control, 1);

            var after = HsvOf(shown.Selector.SelectedColor);
            Assert.Equal(before.H!.Value, after.H!.Value, HueTolerance);
            Assert.Equal(before.S!.Value, after.S!.Value, 0.01);
        }

        [AvaloniaFact]
        public void Wheel_CtrlAfterAColorFromOutside_StartsFromTheNewColor()
        {
            var shown = Show("#FF336699");
            Wheel(shown.Swatch, KeyModifiers.Control, -1);
            shown.Model.Value = "#FF20A040";
            Dispatcher.UIThread.RunJobs();
            var before = HsvOf(shown.Selector.SelectedColor);

            Wheel(shown.Swatch, KeyModifiers.Control, 1);

            var after = HsvOf(shown.Selector.SelectedColor);
            Assert.Equal(before.H!.Value, after.H!.Value, HueTolerance);
            Assert.Equal(before.V + SelectorColor.WheelValueStep, after.V, ByteTolerance);
        }

        [AvaloniaFact]
        public void Wheel_Plain_LeavesTheColor()
        {
            var shown = Show("#FF804020");

            Wheel(shown.Swatch, KeyModifiers.None, 1);

            Assert.Equal("#FF804020", shown.Model.Value);
        }

        [AvaloniaFact]
        public void Wheel_CtrlOnADisabledSelector_LeavesTheColor()
        {
            var shown = Show("#FF804020");
            shown.Selector.IsEnabled = false;
            Dispatcher.UIThread.RunJobs();

            Wheel(shown.Swatch, KeyModifiers.Control, 1);

            Assert.Equal("#FF804020", shown.Model.Value);
        }

        [AvaloniaFact]
        public void Wheel_Ctrl_KeepsTheAlpha()
        {
            var shown = Show("#80804020");

            Wheel(shown.Swatch, KeyModifiers.Control, 1);

            Assert.Equal(0x80, shown.Selector.SelectedColor.A);
        }

        [AvaloniaFact]
        public void Wheel_Ctrl_KeepsThePopupClosed()
        {
            var shown = Show("#FF804020");

            Wheel(shown.Swatch, KeyModifiers.Control, 1);

            Assert.False(shown.Swatch.IsChecked);
            Assert.False(shown.Swatch.GetLogicalDescendants().OfType<Popup>().Single().IsOpen);
        }

        [AvaloniaFact]
        public void Wheel_Ctrl_WritesTheHexToTheSource()
        {
            var shown = Show("#FF804020");

            Wheel(shown.Swatch, KeyModifiers.Control, 1);

            Assert.NotEqual("#FF804020", shown.Model.Value);
            Assert.Equal(Color.Parse(shown.Model.Value), shown.Selector.SelectedColor);
        }

        [AvaloniaFact]
        public void Wheel_CtrlFromTheOpenPopup_LeavesTheColor()
        {
            var shown = Show("#FF804020");
            shown.Swatch.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            var popup = shown.Swatch.GetLogicalDescendants().OfType<Popup>().Single();
            Assert.True(popup.IsOpen);
            var frame = (Control)popup.Child!;

            Wheel(frame, KeyModifiers.Control, 1);

            Assert.Equal("#FF804020", shown.Model.Value);
            shown.Swatch.IsChecked = false;
        }
    }
}
