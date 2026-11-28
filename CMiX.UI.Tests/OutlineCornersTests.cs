// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.UI.AttachedProperties;
using CMiX.UI.Controls.Number;
using CMiX.UI.Converters;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The outline of a value has the corners of its place: all corners alone, the left corners first in a joined row.
    public class OutlineCornersTests
    {
        private static CornerRadius Radius(string key) => Tokens.Get<CornerRadius>(key);

        private static DockPanelPositioned RowWithFirst(Control first)
        {
            DockPanel.SetDock(first, Dock.Left);
            return new DockPanelPositioned { Width = 300, Children = { first, new Button() } };
        }

        [AvaloniaFact]
        public void Show_ASliderAlone_HasAllCornersRound()
        {
            var slider = new SliderCMiX { Width = 160 };
            TestWindow.Show(slider, 300, 100);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Radius("CornerRadiusAll"), Parts.Find<Border>(slider, "sliderBorder").CornerRadius);
        }

        [AvaloniaFact]
        public void Show_ASliderFirstInAJoinedRow_HasTheLeftCornersRound()
        {
            var slider = new SliderCMiX { Width = 160 };
            TestWindow.Show(RowWithFirst(slider), 400, 100);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(ControlPosition.Left, PositionedControl.GetPosition(slider));
            Assert.Equal(ControlPositionRules.CornersOf(ControlPosition.Left, false, ControlPosition.All, Radius("CornerRadiusAll").TopLeft, CornerSide.All), Parts.Find<Border>(slider, "sliderBorder").CornerRadius);
        }

        [AvaloniaFact]
        public void Show_ADragValueAlone_HasAllCornersRound()
        {
            var value = new DragValue { Width = 160 };
            TestWindow.Show(value, 300, 100);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Radius("CornerRadiusAll"), Parts.Find<Border>(value, "borderValueDisplay").CornerRadius);
        }

        [AvaloniaFact]
        public void Show_ADragValueFirstInAJoinedRow_HasTheLeftCornersRound()
        {
            var value = new DragValue { Width = 160 };
            TestWindow.Show(RowWithFirst(value), 400, 100);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(ControlPosition.Left, PositionedControl.GetPosition(value));
            Assert.Equal(ControlPositionRules.CornersOf(ControlPosition.Left, false, ControlPosition.All, Radius("CornerRadiusAll").TopLeft, CornerSide.All), Parts.Find<Border>(value, "borderValueDisplay").CornerRadius);
        }

        [AvaloniaFact]
        public void Show_ADragValueInlineCaption_HasAllCornersRound()
        {
            var value = new DragValue { Width = 160, Theme = Tokens.Theme("DragValueInlineCaption") };
            TestWindow.Show(value, 300, 100);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Radius("CornerRadiusAll"), Parts.Find<Border>(value, "borderValueDisplay").CornerRadius);
        }
    }
}
