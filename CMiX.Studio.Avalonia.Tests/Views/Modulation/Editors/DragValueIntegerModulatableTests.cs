// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Number;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Editors;

// The field shows the whole number of the engine.
public sealed class DragValueIntegerModulatableTests : IDisposable
{
    private const int Stored = 5;

    private readonly ModulatorOutputScreen screen = new();
    private readonly Blur blur;

    public DragValueIntegerModulatableTests()
    {
        blur = screen.Create<Blur>();
        blur.Samples.Value = Stored;
    }

    public void Dispose() => screen.Dispose();

    [AvaloniaFact]
    public void Frame_AModulatedValueWithAFreshOutput_ShowsTheOutput()
    {
        var modulator = Bind(blur);
        var view = new CMiX.Studio.Avalonia.Views.Blur { DataContext = blur };
        screen.ShowWithContext(view);
        var field = view.GetVisualDescendants().OfType<DragValueIntegerModulatable>().Single(control => control.DataContext == blur.Samples);

        foreach (var number in new[] { 12, -3 })
        {
            screen.Receive(modulator, number);
            screen.RunFrames();

            AssertShows(field, number);
            Assert.Equal(Stored, blur.Samples.Value);
        }
    }

    [AvaloniaFact]
    public void Frame_AfterTheOutputStopsAndComesBack_ShowsTheStoredValueThenTheOutput()
    {
        var modulator = Bind(blur);
        var field = ShowField(blur);

        foreach (var number in new[] { 12, 34 })
        {
            screen.Receive(modulator, number);
            screen.RunFrames();
            AssertShows(field, number);

            screen.PassOneSecond();
            screen.RunFrames();
            AssertShows(field, Stored);
            Assert.Equal(Stored, blur.Samples.Value);
        }
    }

    [AvaloniaFact]
    public void Frame_AValueWithNoModulator_ReadsNothing()
    {
        var field = ShowField(blur);

        screen.RunFrames();

        Assert.Equal(0, screen.ReadCount);
        AssertShows(field, Stored);
    }

    [AvaloniaFact]
    public void SetModulator_ToNone_ShowsTheStoredValueAndIsEditable()
    {
        var field = ShowField(blur);

        foreach (var number in new[] { 12, 34 })
        {
            var modulator = Bind(blur);
            screen.Receive(modulator, number);
            screen.RunFrames();
            AssertShows(field, number);
            Assert.True(DragValueOf(field).IsReadOnly);

            blur.Samples.SetModulatorCommand.Execute(null);
            AssertShows(field, Stored);
            var reads = screen.ReadCount;
            screen.RunFrames();

            AssertShows(field, Stored);
            Assert.False(DragValueOf(field).IsReadOnly);
            Assert.Equal(Stored, blur.Samples.Value);
            Assert.Equal(reads, screen.ReadCount);
        }
    }

    [AvaloniaFact]
    public void DataContext_AnotherValue_ShowsTheOutputOfThatValue()
    {
        var other = screen.Create<Blur>();
        other.Samples.Value = 8;
        var modulator = Bind(blur);
        var otherModulator = Bind(other);
        var field = ShowField(blur);
        screen.Receive(modulator, 12);
        screen.Receive(otherModulator, 34);
        screen.RunFrames();
        AssertShows(field, 12);

        field.DataContext = other.Samples;
        Assert.Null(DragValueOf(field).ShownValue);
        screen.RunFrames();

        AssertShows(field, 34);
        Assert.Equal(Stored, blur.Samples.Value);
        Assert.Equal(8, other.Samples.Value);
    }

    [AvaloniaFact]
    public void Content_TheFieldLeavesTheWindowAndComesBack_ReadsNothingThenShowsTheOutput()
    {
        var modulator = Bind(blur);
        var field = ShowField(blur);

        foreach (var number in new[] { 12, 34 })
        {
            screen.Receive(modulator, number);
            screen.RunFrames();
            AssertShows(field, number);

            screen.Window.Content = null;
            Assert.Null(DragValueOf(field).ShownValue);
            var reads = screen.ReadCount;
            screen.RunFrames();
            Assert.Equal(reads, screen.ReadCount);

            screen.Window.Content = field;
            screen.Receive(modulator, number + 1);
            screen.RunFrames();
            AssertShows(field, number + 1);
            Assert.Equal(Stored, blur.Samples.Value);
        }
    }

    // The last lines change the value, so the test shows that each check can fail.
    [AvaloniaFact]
    public async Task Frame_AFreshOutput_LeavesTheProjectUnchanged()
    {
        var source = screen.AddToTheProject<Blur>(layer => layer.TextureModifierManager);
        source.Samples.Value = Stored;
        var modulator = Bind(source);
        var field = ShowField(source);
        var recorder = await screen.RecordMessages();
        var undo = screen.Provider.GetRequiredService<UndoManager>();
        undo.Clear();
        var unsaved = screen.Provider.GetRequiredService<UnsavedChanges>();
        unsaved.MarkSaved();

        screen.Receive(modulator, 12);
        screen.RunFrames();
        AssertShows(field, 12);
        screen.SendHeldValues();

        Assert.Equal(Stored, source.Samples.Value);
        Assert.Equal(0, undo.StepCount);
        Assert.Empty(recorder.Outgoing);
        Assert.False(unsaved.HasChanges);

        source.Samples.Value = 34;
        screen.SendHeldValues();
        Assert.Equal(1, undo.StepCount);
        Assert.NotEmpty(recorder.Outgoing);
        Assert.True(unsaved.HasChanges);
    }

    private static LFOModulator Bind(Blur source) =>
        ModulatorOutputScreen.Bind(source.ModulatorManager, source.Samples);

    private DragValueIntegerModulatable ShowField(Blur source)
    {
        var field = new DragValueIntegerModulatable { DataContext = source.Samples };
        screen.ShowWithContext(field);
        return field;
    }

    private static DragValue DragValueOf(DragValueIntegerModulatable field) =>
        field.GetVisualDescendants().OfType<DragValue>().Single();

    private static void AssertShows(DragValueIntegerModulatable field, int number)
    {
        var drag = DragValueOf(field);
        var text = drag.GetVisualDescendants().OfType<TextBlock>().Single(part => part.Name == "valueDisplay").Text;
        Assert.Equal(drag.Kind.DisplayText(number), text);
    }
}
