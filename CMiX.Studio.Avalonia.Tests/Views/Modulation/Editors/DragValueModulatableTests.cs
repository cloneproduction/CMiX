// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Number;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Editors;

// The field shows the number of the engine.
public sealed class DragValueModulatableTests : IDisposable
{
    private const float Stored = 0.465f;

    private readonly ModulatorOutputScreen screen = new();
    private readonly BubbleNoise noise;

    public DragValueModulatableTests()
    {
        noise = screen.Create<BubbleNoise>();
        noise.Time.Value = Stored;
    }

    public void Dispose() => screen.Dispose();

    [AvaloniaFact]
    public void Frame_AModulatedValueWithAFreshOutput_ShowsTheOutput()
    {
        var modulator = Bind(noise, noise.Time);
        var view = new CMiX.Studio.Avalonia.Views.BubbleNoise { DataContext = noise };
        screen.ShowWithContext(view);
        var field = view.GetVisualDescendants().OfType<DragValueModulatable>().Single(control => control.DataContext == noise.Time);

        foreach (var number in new[] { 0.25f, -0.5f })
        {
            screen.Receive(modulator, number);
            screen.RunFrames();

            AssertShows(field, number);
        }
    }

    [AvaloniaFact]
    public void Frame_AfterTheOutputStopsAndComesBack_ShowsTheStoredValueThenTheOutput()
    {
        var modulator = Bind(noise, noise.Time);
        var field = ShowField(noise.Time);

        foreach (var number in new[] { 0.25f, 0.75f })
        {
            screen.Receive(modulator, number);
            screen.RunFrames();
            AssertShows(field, number);

            screen.PassOneSecond();
            screen.RunFrames();
            AssertShows(field, Stored);
        }
    }

    [AvaloniaFact]
    public void Frame_AValueWithNoModulator_ReadsNothing()
    {
        var field = ShowField(noise.Time);

        screen.RunFrames();

        Assert.Equal(0, screen.ReadCount);
        AssertShows(field, Stored);
    }

    [AvaloniaFact]
    public void SetModulator_AnotherOne_ShowsTheOutputOfThatModulator()
    {
        var first = Bind(noise, noise.Time);
        var field = ShowField(noise.Time);
        screen.Receive(first, 0.25f);
        screen.RunFrames();
        AssertShows(field, 0.25f);

        var second = Bind(noise, noise.Time);
        screen.Receive(second, 0.75f);
        screen.RunFrames();

        AssertShows(field, 0.75f);
    }

    [AvaloniaFact]
    public void SetModulator_ToNone_ShowsTheStoredValueAndIsEditable()
    {
        var field = ShowField(noise.Time);

        foreach (var number in new[] { 0.25f, 0.75f })
        {
            var modulator = Bind(noise, noise.Time);
            screen.Receive(modulator, number);
            screen.RunFrames();
            AssertShows(field, number);
            Assert.True(DragValueOf(field).IsReadOnly);

            noise.Time.SetModulatorCommand.Execute(null);
            Assert.Null(DragValueOf(field).ShownValue);
            var reads = screen.ReadCount;
            screen.RunFrames();

            AssertShows(field, Stored);
            Assert.False(DragValueOf(field).IsReadOnly);
            Assert.Equal(reads, screen.ReadCount);
        }
    }

    [AvaloniaFact]
    public void DataContext_AnotherValue_ShowsTheOutputOfThatValue()
    {
        var timeModulator = Bind(noise, noise.Time);
        var gainModulator = Bind(noise, noise.Gain);
        var field = ShowField(noise.Time);
        screen.Receive(timeModulator, 0.25f);
        screen.Receive(gainModulator, 0.75f);
        screen.RunFrames();
        AssertShows(field, 0.25f);

        field.DataContext = noise.Gain;
        Assert.Null(DragValueOf(field).ShownValue);
        screen.RunFrames();

        AssertShows(field, 0.75f);
    }

    [AvaloniaFact]
    public void DataContext_AnotherValueWithNoModulator_LeavesTheEarlierValue()
    {
        var field = ShowField(noise.Time);
        field.DataContext = noise.Gain;

        screen.Receive(Bind(noise, noise.Time), 0.25f);
        screen.RunFrames();

        Assert.Equal(0, screen.ReadCount);
        AssertShows(field, noise.Gain.Value);
    }

    [AvaloniaFact]
    public void Remove_TheFieldFromTheWindow_ReadsNoMore()
    {
        var modulator = Bind(noise, noise.Time);
        var field = ShowField(noise.Time);

        foreach (var number in new[] { 0.25f, 0.75f })
        {
            screen.Receive(modulator, number);
            screen.RunFrames();
            AssertShows(field, number);

            screen.Window.Content = null;
            Assert.Null(DragValueOf(field).ShownValue);
            var reads = screen.ReadCount;
            modulator = Bind(noise, noise.Time);
            screen.RunFrames();
            Assert.Equal(reads, screen.ReadCount);

            screen.Window.Content = field;
        }
    }

    [AvaloniaFact]
    public void Show_InAWindowWithNoContext_ShowsTheStoredValue()
    {
        screen.Receive(Bind(noise, noise.Time), 0.25f);
        var field = new DragValueModulatable { DataContext = noise.Time };
        screen.Show(new Window { Content = field, Width = 400, Height = 100 });

        screen.RunFrames();

        AssertShows(field, Stored);
        Assert.Equal(0, screen.ReadCount);
    }

    // The last lines change the value, so the test shows that each check can fail.
    [AvaloniaFact]
    public async Task Frame_AFreshOutput_LeavesTheProjectUnchanged()
    {
        var source = screen.AddToTheProject<BubbleNoise>(MaskTexturesOf);
        source.Time.Value = Stored;
        var modulator = Bind(source, source.Time);
        var field = ShowField(source.Time);
        var recorder = await screen.RecordMessages();
        var undo = screen.Provider.GetRequiredService<UndoManager>();
        undo.Clear();
        var unsaved = screen.Provider.GetRequiredService<UnsavedChanges>();
        unsaved.MarkSaved();

        screen.Receive(modulator, 0.25f);
        screen.RunFrames();
        AssertShows(field, 0.25f);
        screen.SendHeldValues();

        Assert.Equal(Stored, source.Time.Value);
        Assert.Equal(0, undo.StepCount);
        Assert.Empty(recorder.Outgoing);
        Assert.False(unsaved.HasChanges);

        source.Time.Value = 0.75f;
        screen.SendHeldValues();
        Assert.Equal(1, undo.StepCount);
        Assert.NotEmpty(recorder.Outgoing);
        Assert.True(unsaved.HasChanges);
    }

    private static PrefabManager MaskTexturesOf(Layer layer)
    {
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        return ((Entity)layer.ModelEntityManager.SelectedItem).Texture.MaskTexture.TextureManager;
    }

    private static LFOModulator Bind(BubbleNoise source, ModulatableValue<float> target) =>
        ModulatorOutputScreen.Bind(source.ModulatorManager, target);

    private DragValueModulatable ShowField(ModulatableValue<float> value)
    {
        var field = new DragValueModulatable { DataContext = value };
        screen.ShowWithContext(field);
        return field;
    }

    private static DragValue DragValueOf(DragValueModulatable field) =>
        field.GetVisualDescendants().OfType<DragValue>().Single();

    private static void AssertShows(DragValueModulatable field, float number)
    {
        var drag = DragValueOf(field);
        var text = drag.GetVisualDescendants().OfType<TextBlock>().Single(part => part.Name == "valueDisplay").Text;
        Assert.Equal(drag.Kind.DisplayText(number), text);
    }
}
