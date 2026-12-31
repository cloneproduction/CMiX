// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.UI.Controls.Number;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Avalonia.VisualTree;
using Xunit;

namespace CMiX.UI.Tests.Controls.Number;

using Parts = CMiX.UI.Tests.Support.Parts;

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

    // ShownValue changes only the fill and the text. The value and its source stay.

    [AvaloniaTheory]
    [InlineData(6, 0.6)]
    [InlineData(25, 1)]
    [InlineData(-3, 0)]
    public void ShownValue_SetThenNull_MovesTheFillAndTheTextAndNotTheValue(double shown, double fill)
    {
        var model = new NumberValue(4);
        var slider = ShowBound(model);

        for (var round = 0; round < 2; round++)
        {
            slider.ShownValue = shown;
            AssertShows(slider, shown, fill);
            Assert.Equal(4, slider.Value);
            Assert.Equal(4, model.Value);

            slider.ShownValue = null;
            slider.ShownValue = null;
            AssertShows(slider, 4, 0.4);
            Assert.Equal(4, slider.Value);
            Assert.Equal(4, model.Value);
        }
    }

    [AvaloniaFact]
    public void Value_ChangedWhileAShownValueIsSet_KeepsTheFillAndTheTextOfTheShownValue()
    {
        var model = new NumberValue(4);
        var slider = ShowBound(model);
        slider.ShownValue = 6;

        model.Value = 8;

        AssertShows(slider, 6, 0.6);
        Assert.Equal(8, slider.Value);

        slider.ShownValue = null;
        AssertShows(slider, 8, 0.8);
    }

    [AvaloniaFact]
    public void DisplayValue_ShownValueOrValueChanges_RaisesOnlyWhenTheShownNumberChanges()
    {
        var slider = new SliderCMiX { Maximum = 10, Value = 4 };
        var raised = new List<(double Old, double New)>();
        slider.PropertyChanged += (_, change) =>
        {
            if (change.Property == SliderCMiX.DisplayValueProperty)
                raised.Add(change.GetOldAndNewValue<double>());
        };

        slider.Value = 5;
        slider.ShownValue = 7;
        slider.Value = 6;
        slider.ShownValue = null;

        Assert.Equal([(4, 5), (5, 7), (7, 6)], raised);
    }

    [AvaloniaFact]
    public void CopyValueText_WithAShownValue_IsTheValue()
    {
        var slider = new SliderCMiX { Maximum = 10, Value = 4, ShownValue = 7 };

        Assert.Equal(ValueText.Format(4), ((IValueText)slider).CopyValueText());
    }

    [AvaloniaFact]
    public void Reset_WithAShownValue_ResetsTheValueAndKeepsTheShownValue()
    {
        var model = new NumberValue(4);
        var slider = ShowBound(model);
        slider.ShownValue = 7;

        model.ResetCommand.Execute(null);

        Assert.Equal(0, slider.Value);
        AssertShows(slider, 7, 0.7);
    }

    // The track does not write the value, so each input writes it and the fill follows.

    [AvaloniaFact]
    public void Drag_OnTheSlider_WritesTheValueAndMovesTheFill()
    {
        using var cursor = new CursorSpy();
        var model = new NumberValue(4);
        var slider = ShowBound(model);
        var window = (Window)TopLevel.GetTopLevel(slider)!;
        var start = PointerInput.CenterOf(window, slider);

        PointerInput.Drag(window, start, start + new Point(20, 0), start + new Point(60, 0));

        Assert.True(slider.Value > 4);
        Assert.Equal(slider.Value, model.Value);
        AssertShows(slider, slider.Value, slider.Value / 10);
    }

    // A drag starts at the value, not at the shown value.
    [AvaloniaFact]
    public void Drag_WithAShownValue_StartsAtTheValue()
    {
        using var cursor = new CursorSpy();
        var plain = ShowBound(new NumberValue(4));
        var shown = ShowBound(new NumberValue(4));
        shown.ShownValue = 9;

        foreach (var slider in new[] { plain, shown })
        {
            var window = (Window)TopLevel.GetTopLevel(slider)!;
            var start = PointerInput.CenterOf(window, slider);
            PointerInput.Drag(window, start, start + new Point(20, 0), start + new Point(60, 0));
        }

        Assert.NotEqual(4, plain.Value);
        Assert.Equal(plain.Value, shown.Value);
        AssertShows(shown, 9, 0.9);
    }

    [AvaloniaFact]
    public void Type_ANumberAndEnter_WritesTheValueAndMovesTheFill()
    {
        using var cursor = new CursorSpy();
        var model = new NumberValue(4);
        var slider = ShowBound(model);
        var window = (Window)TopLevel.GetTopLevel(slider)!;

        PointerInput.Click(window, PointerInput.CenterOf(window, slider));
        Assert.True(slider.IsEditing);
        Parts.Find<TextBox>(slider, "PART_TextBox").Text = "7";
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();

        Assert.False(slider.IsEditing);
        Assert.Equal(7, model.Value);
        AssertShows(slider, 7, 0.7);
    }

    [AvaloniaFact]
    public void ArrowKeys_OnTheSlider_WriteTheValueAndMoveTheFill()
    {
        var model = new NumberValue(4);
        var slider = ShowBound(model);
        slider.SmallChange = 1;

        KeyInput.Press(slider, Key.Right, 2);
        Assert.Equal(6, model.Value);
        AssertShows(slider, 6, 0.6);

        KeyInput.Press(slider, Key.Left);
        Assert.Equal(5, model.Value);
        AssertShows(slider, 5, 0.5);
    }

    private static SliderCMiX ShowBound(NumberValue model)
    {
        var slider = new SliderCMiX { Minimum = 0, Maximum = 10, Width = 300, Height = 30, DataContext = model };
        slider.Bind(RangeBase.ValueProperty, new Binding("Value", BindingMode.TwoWay));
        TestWindow.ShowWithoutClips(slider, 400, 100);
        return slider;
    }

    // The fill is the part of the width of the track, from 0 to 1.
    private static void AssertShows(SliderCMiX slider, double number, double fill)
    {
        Dispatcher.UIThread.RunJobs();
        var track = Parts.Find<Track>(slider, "PART_Track");
        var filled = Parts.Find<RepeatButton>(slider, "PART_DecreaseButton");

        Assert.Equal(ValueText.FormatDisplay(number), Parts.Find<TextBlock>(slider, "valueDisplay").Text);
        Assert.InRange(filled.Bounds.Width, track.Bounds.Width * fill - 1, track.Bounds.Width * fill + 1);
    }
}
