// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Store;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Controls.Number;
using Microsoft.Extensions.DependencyInjection;
using VL.Lib.Collections;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Editors;

// The field shows the number of the engine. The peer runs on a store in memory, and the messages are a fake.
public sealed class DragValueModulatableTests : IDisposable
{
    private const string Prefix = "cmix:test:field";
    private const float Stored = 0.465f;

    private readonly TestWindows windows = new();
    private readonly FakeTimeProvider time = new();
    private readonly IServiceProvider provider;
    private readonly FakeLatestMessages messages;
    private readonly SyncPeer peer;
    private readonly BubbleNoise noise;
    private Window? shown;

    public DragValueModulatableTests()
    {
        provider = TestServiceProviderFactory.Create(services =>
        {
            services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => _ => new InMemorySyncStore());
            services.AddSingleton<TimeProvider>(time);
        });
        messages = provider.GetRequiredService<FakeLatestMessages>();
        peer = provider.GetRequiredService<SyncPeer>();
        // The peer can post after its test ends. Dispatcher.UIThread is then the dispatcher of the next test.
        var dispatcher = Dispatcher.UIThread;
        peer.SetDispatcher(action => dispatcher.Post(action));
        provider.GetRequiredService<EngineMessages>().Attach(peer);
        peer.Start(SyncOptions.Defaults with { KeyPrefix = Prefix });
        noise = (BubbleNoise)provider.GetRequiredService<ControlFactory>().Create(typeof(BubbleNoise));
        noise.Time.Value = Stored;
    }

    public void Dispose()
    {
        windows.Dispose();
        peer.Stop();
        provider.GetRequiredService<TempFolder>().Dispose();
    }

    [AvaloniaFact]
    public void Frame_AModulatedValueWithAFreshOutput_ShowsTheOutput()
    {
        var modulator = Bind(noise, noise.Time);
        var view = new CMiX.Studio.Avalonia.Views.BubbleNoise { DataContext = noise };
        ShowWithContext(view);
        var field = view.GetVisualDescendants().OfType<DragValueModulatable>().Single(control => control.DataContext == noise.Time);

        foreach (var number in new[] { 0.25f, -0.5f })
        {
            Receive(modulator, number);
            RunFrames();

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
            Receive(modulator, number);
            RunFrames();
            AssertShows(field, number);

            time.Now += time.TimestampFrequency;
            RunFrames();
            AssertShows(field, Stored);
        }
    }

    [AvaloniaFact]
    public void Frame_AValueWithNoModulator_ReadsNothing()
    {
        var field = ShowField(noise.Time);

        RunFrames();

        Assert.Equal(0, messages.ReadCount);
        AssertShows(field, Stored);
    }

    [AvaloniaFact]
    public void SetModulator_AnotherOne_ShowsTheOutputOfThatModulator()
    {
        var first = Bind(noise, noise.Time);
        var field = ShowField(noise.Time);
        Receive(first, 0.25f);
        RunFrames();
        AssertShows(field, 0.25f);

        var second = Bind(noise, noise.Time);
        Receive(second, 0.75f);
        RunFrames();

        AssertShows(field, 0.75f);
    }

    [AvaloniaFact]
    public void SetModulator_ToNone_ShowsTheStoredValueAndIsEditable()
    {
        var field = ShowField(noise.Time);

        foreach (var number in new[] { 0.25f, 0.75f })
        {
            var modulator = Bind(noise, noise.Time);
            Receive(modulator, number);
            RunFrames();
            AssertShows(field, number);
            Assert.True(DragValueOf(field).IsReadOnly);

            noise.Time.SetModulatorCommand.Execute(null);
            Assert.Null(DragValueOf(field).ShownValue);
            var reads = messages.ReadCount;
            RunFrames();

            AssertShows(field, Stored);
            Assert.False(DragValueOf(field).IsReadOnly);
            Assert.Equal(reads, messages.ReadCount);
        }
    }

    [AvaloniaFact]
    public void DataContext_AnotherValue_ShowsTheOutputOfThatValue()
    {
        var timeModulator = Bind(noise, noise.Time);
        var gainModulator = Bind(noise, noise.Gain);
        var field = ShowField(noise.Time);
        Receive(timeModulator, 0.25f);
        Receive(gainModulator, 0.75f);
        RunFrames();
        AssertShows(field, 0.25f);

        field.DataContext = noise.Gain;
        Assert.Null(DragValueOf(field).ShownValue);
        RunFrames();

        AssertShows(field, 0.75f);
    }

    [AvaloniaFact]
    public void DataContext_AnotherValueWithNoModulator_LeavesTheEarlierValue()
    {
        var field = ShowField(noise.Time);
        field.DataContext = noise.Gain;

        Receive(Bind(noise, noise.Time), 0.25f);
        RunFrames();

        Assert.Equal(0, messages.ReadCount);
        AssertShows(field, noise.Gain.Value);
    }

    [AvaloniaFact]
    public void Remove_TheFieldFromTheWindow_ReadsNoMore()
    {
        var modulator = Bind(noise, noise.Time);
        var field = ShowField(noise.Time);

        foreach (var number in new[] { 0.25f, 0.75f })
        {
            Receive(modulator, number);
            RunFrames();
            AssertShows(field, number);

            shown!.Content = null;
            Assert.Null(DragValueOf(field).ShownValue);
            var reads = messages.ReadCount;
            modulator = Bind(noise, noise.Time);
            RunFrames();
            Assert.Equal(reads, messages.ReadCount);

            shown.Content = field;
        }
    }

    [AvaloniaFact]
    public void Show_InAWindowWithNoContext_ShowsTheStoredValue()
    {
        Receive(Bind(noise, noise.Time), 0.25f);
        var field = new DragValueModulatable { DataContext = noise.Time };
        Show(new Window { Content = field, Width = 400, Height = 100 });

        RunFrames();

        AssertShows(field, Stored);
        Assert.Equal(0, messages.ReadCount);
    }

    // The last lines change the value, so the test shows that each check can fail.
    [AvaloniaFact]
    public async Task Frame_AFreshOutput_LeavesTheProjectUnchanged()
    {
        var source = AddNoiseToTheProject();
        source.Time.Value = Stored;
        var modulator = Bind(source, source.Time);
        var field = ShowField(source.Time);
        var recorder = await RecordMessages();
        var undo = provider.GetRequiredService<UndoManager>();
        undo.Clear();
        var unsaved = provider.GetRequiredService<UnsavedChanges>();
        unsaved.MarkSaved();

        Receive(modulator, 0.25f);
        RunFrames();
        AssertShows(field, 0.25f);
        SendHeldValues();

        Assert.Equal(Stored, source.Time.Value);
        Assert.Equal(0, undo.StepCount);
        Assert.Empty(recorder.Outgoing);
        Assert.False(unsaved.HasChanges);

        source.Time.Value = 0.75f;
        SendHeldValues();
        Assert.Equal(1, undo.StepCount);
        Assert.NotEmpty(recorder.Outgoing);
        Assert.True(unsaved.HasChanges);
    }

    private BubbleNoise AddNoiseToTheProject()
    {
        var project = provider.GetRequiredService<Project>();
        project.CompositionManager.AddItem(typeof(Composition));
        var composition = (Composition)project.CompositionManager.SelectedItem;
        composition.LayerManager.AddItem(typeof(Layer));
        var layer = (Layer)composition.LayerManager.SelectedItem;
        layer.ModelEntityManager.AddItem(typeof(Entity));
        var textures = ((Entity)layer.ModelEntityManager.SelectedItem).Texture.MaskTexture.TextureManager;
        textures.AddItem(typeof(BubbleNoise));
        provider.GetRequiredService<ControlRegistry>().ActivateAll();
        return (BubbleNoise)textures.SelectedItem;
    }

    // The peer stops first, because it closes its gate for the messages while it is not joined.
    private async Task<RecordingMessageSender> RecordMessages()
    {
        peer.Stop();
        await peer.Stopped;
        Dispatcher.UIThread.RunJobs();
        SendHeldValues();

        var messenger = provider.GetRequiredService<ControlMessenger>();
        messenger.IsPeerGateClosed = false;
        var recorder = new RecordingMessageSender();
        messenger.Register(recorder);
        return recorder;
    }

    private void SendHeldValues()
    {
        time.Now += time.TimestampFrequency;
        time.FireDueTimers();
        Dispatcher.UIThread.RunJobs();
    }

    private static LFOModulator Bind(BubbleNoise source, ModulatableValue<float> target)
    {
        source.ModulatorManager.AddItem(typeof(LFOModulator));
        var modulator = (LFOModulator)source.ModulatorManager.ManagerData.Items[^1];
        target.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs[0]));
        return modulator;
    }

    private void Receive(LFOModulator modulator, float number) =>
        messages.Set($"{Prefix}:modulators:ModulatorOutput:{modulator.ID}:Value", new LatestMessage(PayloadOf(number), time.Now));

    // The bytes that the engine sends: its time and the numbers of the output.
    private static byte[] PayloadOf(float number) =>
        MessagePackSerialization.Serialize((1234.5, Spread.Create(number))).ToArray();

    private DragValueModulatable ShowField(ModulatableValue<float> value)
    {
        var field = new DragValueModulatable { DataContext = value };
        ShowWithContext(field);
        return field;
    }

    private void ShowWithContext(Control content)
    {
        var window = new Window { Content = content, Width = 500, Height = 1600 };
        WindowContext.SetContext(window, provider.GetRequiredService<WindowContext>());
        Show(window);
    }

    private void Show(Window window)
    {
        shown = windows.Add(window);
        shown.Show();
        Dispatcher.UIThread.RunJobs();
    }

    // Avalonia paces the animation frames in real time, so a fixed number of ticks can hold no frame.
    private void RunFrames()
    {
        for (var frame = 0; frame < 2; frame++)
            RunOneFrame();
    }

    private void RunOneFrame()
    {
        var isDone = false;
        shown!.RequestAnimationFrame(_ => isDone = true);
        var watch = Stopwatch.StartNew();
        while (!isDone)
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), "The window gave no animation frame.");
            Thread.Sleep(1);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }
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
