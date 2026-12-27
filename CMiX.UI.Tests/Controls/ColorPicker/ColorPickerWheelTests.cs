// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.ColorPicker;

// A drag of the color wheel keeps its point on the disc. A drag back from far outside moves the indicator at once.
public class ColorPickerWheelTests
{
    [AvaloniaFact]
    public void Drag_BackFromFarOutside_MovesTheIndicatorAtOnce()
    {
        var (wheel, window, _) = ColorWheelHost.Show();
        var pointer = PointerInput.NewPointer();
        var center = wheel.TranslatePoint(new Point(100, 100), window)!.Value;

        PointerInput.Press(wheel, pointer, new Point(center.X + 1, center.Y), window);
        PointerInput.Move(wheel, pointer, new Point(center.X + 300, center.Y), window);
        Assert.Equal(1, wheel.Color.HsvSaturation, 0.001);

        PointerInput.Move(wheel, pointer, new Point(center.X + 280, center.Y), window);

        Assert.InRange(wheel.Color.HsvSaturation, 0.7, 0.9);
        Assert.InRange(wheel.Color.HsvHue, 0, 1);
    }

    [AvaloniaFact]
    public void Thumb_ANewSelectedColor_HasTheColorAndItsAlpha()
    {
        var (wheel, _, _) = ColorWheelHost.Show();
        var color = Color.FromArgb(0x80, 0x10, 0x20, 0x30);

        wheel.SelectedColor = color;
        Dispatcher.UIThread.RunJobs();

        var thumb = wheel.GetVisualDescendants().OfType<Ellipse>().Single(ellipse => ellipse.Name == "PART_CursorEllipse");
        var fill = Assert.IsAssignableFrom<ISolidColorBrush>(thumb.Fill);
        Assert.Equal(color, fill.Color);
        Assert.Equal(1, fill.Opacity);
    }
}
