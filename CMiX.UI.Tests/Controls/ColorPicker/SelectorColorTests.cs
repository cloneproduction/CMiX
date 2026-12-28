// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Controls.ColorPicker;

// The box shows the color of the text. It writes the text only when the user gives another color.
public class SelectorColorTests
{
    private sealed class Shown
    {
        public Shown(string text)
        {
            Model = new StringValue { Value = text };
            Model.PropertyChanged += CountWrite;
            Selector = new SelectorColor { DataContext = Model, Width = 200, Height = 40 };
            Window = TestWindow.Show(Selector, 300, 200);
            Dispatcher.UIThread.RunJobs();
        }

        public StringValue Model { get; }
        public SelectorColor Selector { get; }
        public Window Window { get; }
        public int Writes { get; private set; }

        private void CountWrite(object? sender, PropertyChangedEventArgs e) => Writes++;

        public ColorPickerFull OpenPicker()
        {
            var swatch = Selector.FindControl<ToggleButton>("popupToggle")!;
            swatch.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            var popup = swatch.GetLogicalDescendants().OfType<Popup>().Single();
            Assert.True(popup.IsOpen);
            return popup.GetLogicalDescendants().OfType<ColorPickerFull>().Single();
        }

        // The wheel and the sliders of the picker change its red, green, blue and alpha.
        public void PickRed(double red)
        {
            OpenPicker().Color.Red = red;
            Dispatcher.UIThread.RunJobs();
        }
    }

    [AvaloniaTheory]
    [InlineData("#ffffffff")]
    [InlineData("#FFFFFF")]
    [InlineData("White")]
    [InlineData("#80ff0000")]
    public void Show_AColorInAnyForm_WritesNothing(string text)
    {
        var shown = new Shown(text);

        Assert.Equal(Color.Parse(text), shown.Selector.SelectedColor);
        Assert.Equal(Color.Parse(text), shown.OpenPicker().SelectedColor);
        Assert.Equal(text, shown.Model.Value);
        Assert.Equal(0, shown.Writes);
    }

    [AvaloniaTheory]
    [InlineData("#ffffffff")]
    [InlineData("#FFFFFF")]
    [InlineData("White")]
    [InlineData("#80ff0000")]
    public void Show_ASecondTime_WritesNothing(string text)
    {
        var shown = new Shown(text);

        shown.Selector.DataContext = new StringValue { Value = "#FF336699" };
        Dispatcher.UIThread.RunJobs();
        shown.Selector.DataContext = shown.Model;
        Dispatcher.UIThread.RunJobs();
        shown.Window.Content = null;
        Dispatcher.UIThread.RunJobs();
        shown.Window.Content = shown.Selector;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Color.Parse(text), shown.Selector.SelectedColor);
        Assert.Equal(text, shown.Model.Value);
        Assert.Equal(0, shown.Writes);
    }

    [AvaloniaFact]
    public void Pick_AColor_WritesOneTime()
    {
        var shown = new Shown("#ff000000");

        shown.PickRed(1);

        Assert.Equal("#FFFF0000", shown.Model.Value);
        Assert.Equal(1, shown.Writes);
    }

    [AvaloniaFact]
    public void Paste_AColor_WritesOneTime()
    {
        var shown = new Shown("#ffffffff");

        ((IValueText)shown.Selector).PasteValueText("red");
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("#FFFF0000", shown.Model.Value);
        Assert.Equal(1, shown.Writes);
    }

    [AvaloniaFact]
    public void Wheel_OneStepWithCtrl_WritesOneTime()
    {
        var shown = new Shown("#ffffffff");
        var swatch = shown.Selector.FindControl<ToggleButton>("popupToggle")!;

        swatch.RaiseEvent(new PointerWheelEventArgs(
            swatch, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), shown.Window,
            new Point(10, 10), 0, new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other),
            KeyModifiers.Control, new Vector(0, -1))
        { RoutedEvent = InputElement.PointerWheelChangedEvent });
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("#FFF2F2F2", shown.Model.Value);
        Assert.Equal(1, shown.Writes);
    }

    [AvaloniaFact]
    public void Pick_AfterATextThatIsNoColor_WritesThePick()
    {
        var shown = new Shown("no color");
        Assert.Equal("no color", shown.Model.Value);
        Assert.Equal(0, shown.Writes);

        shown.PickRed(0.2);

        Assert.Equal(ValueText.Format(shown.Selector.SelectedColor), shown.Model.Value);
        Assert.Equal(0x33, Color.Parse(shown.Model.Value).R);
        Assert.Equal(1, shown.Writes);
    }

    [AvaloniaFact]
    public void DataContext_BecomesNull_WritesNothing()
    {
        var shown = new Shown("#ffffffff");

        shown.Selector.DataContext = null;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("#ffffffff", shown.Model.Value);
        Assert.Equal(0, shown.Writes);
    }
}
