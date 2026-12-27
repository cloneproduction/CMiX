// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.VisualTree;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.ColorPicker;

// The full picker shows the brightness slider beside the wheel, and the seven sliders of ColorPickerSliders.
public class ColorPickerFullTests
{
    private static List<SliderCMiX> SlidersOf(Control picker)
    {
        TestWindow.Show(picker, 400, 900);
        return picker.GetVisualDescendants().OfType<SliderCMiX>().ToList();
    }

    private static void AssertFromZeroToOne(IEnumerable<SliderCMiX> sliders)
    {
        Assert.All(sliders, slider =>
        {
            Assert.Equal(0, slider.Minimum);
            Assert.Equal(1, slider.Maximum);
        });
    }

    [AvaloniaFact]
    public void Show_TheFullPicker_EverySliderGoesFromZeroToOne()
    {
        var sliders = SlidersOf(new ColorPickerFull());

        Assert.Equal(8, sliders.Count);
        Assert.Single(sliders, slider => slider.Orientation == Orientation.Vertical);
        AssertFromZeroToOne(sliders);
    }

    [AvaloniaFact]
    public void Show_TheSlidersOfThePicker_EverySliderGoesFromZeroToOne()
    {
        var sliders = SlidersOf(new ColorPickerSliders());

        Assert.Equal(7, sliders.Count);
        AssertFromZeroToOne(sliders);
    }
}
