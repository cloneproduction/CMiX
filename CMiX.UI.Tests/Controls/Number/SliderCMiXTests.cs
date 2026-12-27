// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using Avalonia.VisualTree;
using Xunit;

namespace CMiX.UI.Tests.Controls.Number;

// A press on a SliderCMiX does not take the focus: the theme makes the slider not focusable.
public class SliderCMiXTests
{
    [AvaloniaFact]
    public void Press_OnTheSlider_KeepsTheFocusOnTheFocusedControl()
    {
        // A text field ends its edit on a press outside, so the focused control here is not a text field.
        var focused = new Border { Focusable = true, Width = 200, Height = 30 };
        var slider = new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.5, Width = 200, Height = 30, IsEditable = false };
        var window = TestWindow.Show(new StackPanel { Children = { focused, slider } }, 300, 200);
        focused.Focus();
        Dispatcher.UIThread.RunJobs();
        var press = slider.TranslatePoint(new Point(100, 15), window)!.Value;

        window.MouseMove(press);
        window.MouseDown(press, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.False(slider.Focusable);
        Assert.True(focused.IsFocused);
        Assert.False(slider.IsFocused);

        window.MouseUp(press, MouseButton.Left);
    }

    [AvaloniaFact]
    public void Caption_InChinese_IsDrawnInChineseAndStaysEnglish()
    {
        var slider = new SliderCMiX { Caption = "Opacity" };
        TestWindow.Show(slider, 300, 60);
        var text = slider.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Name == "sliderName");

        LanguageScope.Run(new() { ["Opacity"] = "不透明度" }, () =>
        {
            Assert.Equal("不透明度", text.Text);
            Assert.Equal("Opacity", slider.Caption);
        });
        Assert.Equal("Opacity", text.Text);
    }
}
