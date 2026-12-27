// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.ColorPicker;

// The picker hides the inactive mode panel (HSV or RGB) with the class hiddenMode, an opacity and not IsVisible,
// so each panel keeps its room and the picker keeps its height when the mode changes.
// The HEX box is under the sliders in both modes.
public class ColorPickerSlidersTests
{
    [AvaloniaFact]
    public void ColorMode_EachMode_KeepsTheHeightOfThePicker()
    {
        var picker = new ColorPickerSliders
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        };

        var window = new Window
        {
            Content = picker,
            Width = 400,
            Height = 800,
            SizeToContent = SizeToContent.Manual
        };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var radios = picker.GetVisualDescendants().OfType<RadioButton>().ToList();
        var hsvRadio = radios.Single(r => r.Name == "hsvRadio");
        var rgbRadio = radios.Single(r => r.Name == "rgbRadio");

        hsvRadio.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        var baselineHeight = picker.Bounds.Height;
        Assert.True(baselineHeight > 0, "Expected the picker to have measured a positive height.");

        foreach (var radio in new[] { rgbRadio, hsvRadio })
        {
            radio.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(baselineHeight, picker.Bounds.Height);
        }
    }

    [AvaloniaTheory]
    [InlineData("hsvRadio")]
    [InlineData("rgbRadio")]
    public void HexBox_EachMode_IsShownAndEditable(string mode)
    {
        var picker = new ColorPickerSliders();
        var window = new Window { Content = picker, Width = 400, Height = 800 };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        picker.GetVisualDescendants().OfType<RadioButton>().Single(r => r.Name == mode).IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        var hexBox = picker.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "hexBox");
        Assert.True(hexBox.IsEffectivelyVisible);
        Assert.True(hexBox.IsEffectivelyEnabled);
        Assert.Equal(1, hexBox.Opacity);
        Assert.Equal(2, picker.GetVisualDescendants().OfType<RadioButton>().Count());
    }

    [AvaloniaFact]
    public void HexBox_Typing_ChangesTheColorOnlyOnEnter()
    {
        var picker = new ColorPickerSliders();
        var window = new Window { Content = picker, Width = 400, Height = 800 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var before = picker.SelectedColor;
        var hexBox = picker.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "hexBox");
        hexBox.Focus();
        Dispatcher.UIThread.RunJobs();
        hexBox.SelectAll();

        KeyInput.TypeOnFocus(hexBox, "#FF112233");

        Assert.Equal(before, picker.SelectedColor);

        KeyInput.Press(hexBox, Key.Enter);

        Assert.Equal(Color.Parse("#FF112233"), picker.SelectedColor);
    }

    [AvaloniaFact]
    public void HexBox_EnterOnATextThatIsNotAColor_ShowsTheColorAgain()
    {
        var picker = new ColorPickerSliders();
        var window = new Window { Content = picker, Width = 400, Height = 800 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var before = picker.SelectedColor;
        var hexBox = picker.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "hexBox");
        var shown = hexBox.Text;
        hexBox.Focus();
        Dispatcher.UIThread.RunJobs();
        hexBox.SelectAll();

        KeyInput.TypeOnFocus(hexBox, "red?");
        KeyInput.Press(hexBox, Key.Enter);

        Assert.Equal(before, picker.SelectedColor);
        Assert.Equal(shown, hexBox.Text);
    }

    [AvaloniaTheory]
    [InlineData("rgbRadio", "R", -1, "#FF000000")]
    [InlineData("rgbRadio", "G", 1, "#FFFFFF00")]
    [InlineData("rgbRadio", "B", 1, "#FFFF00FF")]
    [InlineData("hsvRadio", "S", -1, "#FFFFFFFF")]
    [InlineData("hsvRadio", "V", -1, "#FF000000")]
    [InlineData("hsvRadio", "Alpha", -1, "#00FF0000")]
    public void Drag_ASliderOfRedToItsEnd_ChangesTheSelectedColor(string mode, string caption, int direction, string expected)
    {
        using var spy = new CursorSpy();
        var picker = new ColorPickerSliders { SelectedColor = Colors.Red, Width = 200 };
        var window = TestWindow.ShowWithoutClips(picker, 1000, 800);
        picker.GetVisualDescendants().OfType<RadioButton>().Single(r => r.Name == mode).IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        TestWindow.Render();
        var slider = picker.GetVisualDescendants().OfType<SliderCMiX>().Single(s => s.Caption == caption);
        var center = PointerInput.CenterOf(window, slider);

        PointerInput.Drag(window, center, center + new Point(direction * 100, 0), center + new Point(direction * 250, 0));

        Assert.Equal(Color.Parse(expected), picker.SelectedColor);
    }
}
