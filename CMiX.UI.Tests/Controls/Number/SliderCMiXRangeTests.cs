// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Number;

// A slider goes from 0 to 1 when the view sets no limits.
public class SliderCMiXRangeTests
{
    [AvaloniaFact]
    public void Show_ANewSlider_GoesFromZeroToOne()
    {
        var slider = new SliderCMiX();
        TestWindow.Show(slider);

        Assert.Equal(0, slider.Minimum);
        Assert.Equal(1, slider.Maximum);
    }

    [AvaloniaFact]
    public void Show_ASliderWithAMaximum_KeepsItsMaximum()
    {
        var slider = new SliderCMiX { Maximum = 4, Value = 3 };
        TestWindow.Show(slider);

        Assert.Equal(0, slider.Minimum);
        Assert.Equal(4, slider.Maximum);
        Assert.Equal(3, slider.Value);
    }
}
