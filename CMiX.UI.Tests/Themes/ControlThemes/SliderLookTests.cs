// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes
{
    // The slider lies on the input surface and fills with the grey SliderFillBrush, not with the accent. The accent is for a control that is on.
    public class SliderLookTests
    {
        private static Color ColorOf(RepeatButton part) => ((ISolidColorBrush)part.Background!).Color;

        private static Color ColorOf(Border part) => ((ISolidColorBrush)part.Background!).Color;

        [AvaloniaFact]
        public void Show_TheSliderFill_IsGreyNotAccent()
        {
            var slider = new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.4, Width = 160 };
            TestWindow.Show(slider, 300, 100);
            var fill = Parts.Find<RepeatButton>(slider, "PART_DecreaseButton");
            var track = Parts.Find<Border>(slider, "sliderSurface");

            Assert.Equal(Tokens.Color("SliderFillBrush"), ColorOf(fill));
            Assert.Equal(Tokens.Color("SurfaceInputBrush"), ColorOf(track));
            Assert.NotEqual(Tokens.Color("AccentBrush"), ColorOf(fill));
            Assert.NotEqual(Tokens.Color("AccentMutedBrush"), ColorOf(fill));

            PseudoClassInput.Set(Parts.Find<Border>(slider, "mainBorder"), ":pointerover");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Color("SliderFillHoverBrush"), ColorOf(fill));
            Assert.Equal(Tokens.Color("SurfaceInputHoverBrush"), ColorOf(track));

            PseudoClassInput.Set(slider, ":pressed");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Tokens.Color("SliderFillPressedBrush"), ColorOf(fill));
            Assert.Equal(Tokens.Color("SurfaceInputPressedBrush"), ColorOf(track));
        }

        // The display text follows ValueText, as the DragValue does: no group separator.
        [AvaloniaFact]
        public void Show_ALargeValue_ShowsNoGroupSeparator()
        {
            CultureScope.Run("en-US", () =>
            {
                var slider = new SliderCMiX { Minimum = 0, Maximum = 10000, Value = 1234.5, Width = 160 };
                TestWindow.Show(slider, 300, 100);

                Assert.Equal("1234.500", Parts.Find<TextBlock>(slider, "valueDisplay").Text);
            });
        }
    }
}
