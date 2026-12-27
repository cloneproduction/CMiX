// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.ColorPicker;

// The RGB values, the HSV values and the selected color of a shown picker stay the same color.
public class ObservableColorTests
{
    private static readonly string[] Members =
    [
        nameof(ObservableColor.Alpha),
        nameof(ObservableColor.Red),
        nameof(ObservableColor.Green),
        nameof(ObservableColor.Blue),
        nameof(ObservableColor.HsvHue),
        nameof(ObservableColor.HsvSaturation),
        nameof(ObservableColor.HsvValue),
    ];

    private static ColorPickerSliders ShowPicker(Color color)
    {
        var picker = new ColorPickerSliders { SelectedColor = color };
        TestWindow.Show(picker, 400, 800);
        return picker;
    }

    [AvaloniaFact]
    public void SetHsvHue_OnRed_UpdatesTheRgbAndTheColorOnce()
    {
        var picker = ShowPicker(Colors.Red);
        var colors = new List<Color>();
        picker.ColorChanged += (_, e) => colors.Add(e.Color);

        picker.Color.HsvHue = 120;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, picker.Color.Red, 6);
        Assert.Equal(1, picker.Color.Green, 6);
        Assert.Equal(0, picker.Color.Blue, 6);
        Assert.Equal(Colors.Lime, picker.SelectedColor);
        Assert.Equal([Colors.Lime], colors);
    }

    [AvaloniaFact]
    public void SetRed_OnYellow_UpdatesTheHsvAndTheColorOnce()
    {
        var picker = ShowPicker(Colors.Yellow);
        var colors = new List<Color>();
        picker.ColorChanged += (_, e) => colors.Add(e.Color);

        picker.Color.Red = 0;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(120, picker.Color.HsvHue, 6);
        Assert.Equal(1, picker.Color.HsvSaturation, 6);
        Assert.Equal(1, picker.Color.HsvValue, 6);
        Assert.Equal(Colors.Lime, picker.SelectedColor);
        Assert.Equal([Colors.Lime], colors);
    }

    [AvaloniaFact]
    public void SelectedColor_ANewColor_UpdatesTheRgbAndTheHsv()
    {
        var picker = ShowPicker(Colors.Red);
        var color = Color.FromArgb(51, 0, 0, 255);

        picker.SelectedColor = color;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0.2, picker.Color.Alpha, 6);
        Assert.Equal(0, picker.Color.Red, 6);
        Assert.Equal(1, picker.Color.Blue, 6);
        Assert.Equal(240, picker.Color.HsvHue, 6);
        Assert.Equal(1, picker.Color.HsvSaturation, 6);
        Assert.Equal(1, picker.Color.HsvValue, 6);
        Assert.Equal(color, picker.SelectedColor);
    }

    [AvaloniaFact]
    public void SetHsvValue_OnRed_NotifiesEachMemberOnce()
    {
        var picker = ShowPicker(Colors.Red);
        var names = new List<string?>();
        picker.Color.PropertyChanged += (_, e) => names.Add(e.PropertyName);

        picker.Color.HsvValue = 0.5;
        Dispatcher.UIThread.RunJobs();

        Assert.All(Members, member => Assert.Single(names, member));
    }
}
