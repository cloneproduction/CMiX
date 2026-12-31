// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Number;
using CMiX.UI.Values;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Editors;

// The fill and the number of the slider show the value of the engine.
public class SliderModulatableTests : IDisposable
{
    private const float Stored = 0.5f;

    private readonly TestWindows windows = new();
    private readonly ModulatorOutputScreen screen = new();
    private readonly Blur blur;

    public SliderModulatableTests()
    {
        blur = screen.Create<Blur>();
        blur.Amount.Value = Stored;
    }

    public void Dispose()
    {
        windows.Dispose();
        screen.Dispose();
    }

    [AvaloniaFact]
    public void Title_OfASliderModulatable_ReachesTheSlider()
    {
        var modifier = (TransformSRTModifier)TestServiceProviderFactory.Create()
            .GetRequiredService<ControlFactory>().Create(typeof(TransformSRTModifier));
        var view = new SliderModulatable { Caption = "X", DataContext = modifier.Position.X };
        ControlTitle.SetText(view, "Position X");
        windows.Add(new Window { Content = view, Width = 400, Height = 100 }).Show();
        Dispatcher.UIThread.RunJobs();

        var slider = view.GetVisualDescendants().OfType<SliderCMiX>().Single();

        Assert.Equal("Position X", ControlTitle.GetText(slider));
    }

    [AvaloniaFact]
    public void Caption_LanguageChangedTwoTimes_IsDrawnInTheLanguageAtOnce()
    {
        var modifier = (TransformSRTModifier)TestServiceProviderFactory.Create()
            .GetRequiredService<ControlFactory>().Create(typeof(TransformSRTModifier));
        var view = new SliderModulatable { DataContext = modifier.Position.X };
        windows.Add(new Window { Content = view, Width = 400, Height = 100 }).Show();
        Dispatcher.UIThread.RunJobs();
        var text = view.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Name == "sliderName");

        for (var i = 0; i < 2; i++)
        {
            Assert.Equal("Position X", text.Text);
            LanguageScope.Run(new() { ["Position"] = "位置" }, () => Assert.Equal("位置 X", text.Text));
        }

        Assert.Equal("Position X", text.Text);
        Assert.Equal("Position X", view.Caption);
    }

    [AvaloniaFact]
    public void Frame_AModulatedValueWithAFreshOutput_ShowsTheOutput()
    {
        var modulator = Bind(blur);
        var view = new CMiX.Studio.Avalonia.Views.Blur { DataContext = blur };
        screen.ShowWithContext(view);
        var field = view.GetVisualDescendants().OfType<SliderModulatable>().Single(control => control.DataContext == blur.Amount);

        foreach (var number in new[] { 0.75f, 0.25f })
        {
            screen.Receive(modulator, number);
            screen.RunFrames();

            AssertShows(field, number, number);
            Assert.Equal(Stored, blur.Amount.Value);
        }
    }

    [AvaloniaTheory]
    [InlineData(2.5f, 1)]
    [InlineData(-3f, 0)]
    public void Frame_AnOutputOutsideTheLimits_ShowsTheNumberAndStopsTheFillAtTheEnd(float number, double fill)
    {
        var modulator = Bind(blur);
        var field = ShowField(blur);

        screen.Receive(modulator, number);
        screen.RunFrames();

        AssertShows(field, number, fill);
        Assert.Equal(Stored, blur.Amount.Value);
    }

    [AvaloniaFact]
    public void Frame_AfterTheOutputStopsAndComesBack_ShowsTheStoredValueThenTheOutput()
    {
        var modulator = Bind(blur);
        var field = ShowField(blur);

        foreach (var number in new[] { 0.75f, 0.25f })
        {
            screen.Receive(modulator, number);
            screen.RunFrames();
            AssertShows(field, number, number);

            screen.PassOneSecond();
            screen.RunFrames();
            AssertShows(field, Stored, Stored);
            Assert.Equal(Stored, blur.Amount.Value);
        }
    }

    [AvaloniaFact]
    public void Frame_AValueWithNoModulator_ReadsNothing()
    {
        var field = ShowField(blur);

        screen.RunFrames();

        Assert.Equal(0, screen.ReadCount);
        AssertShows(field, Stored, Stored);
    }

    [AvaloniaFact]
    public void SetModulator_ToNone_ShowsTheStoredValueAndIsEditable()
    {
        var field = ShowField(blur);

        foreach (var number in new[] { 0.75f, 0.25f })
        {
            var modulator = Bind(blur);
            screen.Receive(modulator, number);
            screen.RunFrames();
            AssertShows(field, number, number);
            Assert.True(SliderOf(field).IsReadOnly);

            blur.Amount.SetModulatorCommand.Execute(null);
            AssertShows(field, Stored, Stored);
            var reads = screen.ReadCount;
            screen.RunFrames();

            AssertShows(field, Stored, Stored);
            Assert.False(SliderOf(field).IsReadOnly);
            Assert.Equal(Stored, blur.Amount.Value);
            Assert.Equal(reads, screen.ReadCount);
        }
    }

    [AvaloniaFact]
    public void DataContext_AnotherValue_ShowsTheOutputOfThatValue()
    {
        var other = screen.Create<Blur>();
        other.Amount.Value = 0.125f;
        var modulator = Bind(blur);
        var otherModulator = Bind(other);
        var field = ShowField(blur);
        screen.Receive(modulator, 0.75f);
        screen.Receive(otherModulator, 0.25f);
        screen.RunFrames();
        AssertShows(field, 0.75, 0.75);

        field.DataContext = other.Amount;
        Assert.Null(SliderOf(field).ShownValue);
        screen.RunFrames();

        AssertShows(field, 0.25, 0.25);
        Assert.Equal(Stored, blur.Amount.Value);
        Assert.Equal(0.125f, other.Amount.Value);
    }

    [AvaloniaFact]
    public void Content_TheSliderLeavesTheWindowAndComesBack_ReadsNothingThenShowsTheOutput()
    {
        var modulator = Bind(blur);
        var field = ShowField(blur);

        foreach (var number in new[] { 0.75f, 0.25f })
        {
            screen.Receive(modulator, number);
            screen.RunFrames();
            AssertShows(field, number, number);

            screen.Window.Content = null;
            Assert.Null(SliderOf(field).ShownValue);
            var reads = screen.ReadCount;
            screen.RunFrames();
            Assert.Equal(reads, screen.ReadCount);

            screen.Window.Content = field;
            screen.Receive(modulator, number + 0.125f);
            screen.RunFrames();
            AssertShows(field, number + 0.125, number + 0.125);
            Assert.Equal(Stored, blur.Amount.Value);
        }
    }

    // The last lines change the value, so the test shows that each check can fail.
    [AvaloniaFact]
    public async Task Frame_AFreshOutput_LeavesTheProjectUnchanged()
    {
        var source = screen.AddToTheProject<Blur>(layer => layer.TextureModifierManager);
        source.Amount.Value = Stored;
        var modulator = Bind(source);
        var field = ShowField(source);
        var recorder = await screen.RecordMessages();
        var undo = screen.Provider.GetRequiredService<UndoManager>();
        undo.Clear();
        var unsaved = screen.Provider.GetRequiredService<UnsavedChanges>();
        unsaved.MarkSaved();

        screen.Receive(modulator, 0.75f);
        screen.RunFrames();
        AssertShows(field, 0.75, 0.75);
        screen.SendHeldValues();

        Assert.Equal(Stored, source.Amount.Value);
        Assert.Equal(0, undo.StepCount);
        Assert.Empty(recorder.Outgoing);
        Assert.False(unsaved.HasChanges);

        source.Amount.Value = 0.25f;
        screen.SendHeldValues();
        Assert.Equal(1, undo.StepCount);
        Assert.NotEmpty(recorder.Outgoing);
        Assert.True(unsaved.HasChanges);
    }

    private static LFOModulator Bind(Blur source) =>
        ModulatorOutputScreen.Bind(source.ModulatorManager, source.Amount);

    private SliderModulatable ShowField(Blur source)
    {
        var field = new SliderModulatable { DataContext = source.Amount };
        screen.ShowWithContext(field);
        return field;
    }

    private static SliderCMiX SliderOf(SliderModulatable field) =>
        field.GetVisualDescendants().OfType<SliderCMiX>().Single();

    // The fill is the part of the width of the track, from 0 to 1.
    private static void AssertShows(SliderModulatable field, double number, double fill)
    {
        Dispatcher.UIThread.RunJobs();
        var slider = SliderOf(field);
        var text = slider.GetVisualDescendants().OfType<TextBlock>().Single(part => part.Name == "valueDisplay").Text;
        var track = slider.GetVisualDescendants().OfType<Track>().Single();
        var filled = slider.GetVisualDescendants().OfType<RepeatButton>().Single(part => part.Name == "PART_DecreaseButton");

        Assert.Equal(number.ToString("0.000"), text);
        Assert.InRange(filled.Bounds.Width, track.Bounds.Width * fill - 1, track.Bounds.Width * fill + 1);
    }
}
