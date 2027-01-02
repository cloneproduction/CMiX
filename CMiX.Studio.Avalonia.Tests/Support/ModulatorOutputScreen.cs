// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.LiveValues;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using Microsoft.Extensions.DependencyInjection;
using VL.Lib.Collections;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Support;

// A window that receives the outputs of the modulators. The peer runs on a store in memory, and the messages are a fake.
internal sealed class ModulatorOutputScreen : IDisposable
{
    private const string Prefix = "cmix:test:modulator-outputs";

    private readonly TestWindows windows = new();
    private readonly FakeTimeProvider time = new();
    private readonly FakeLatestMessages messages;
    private readonly SyncPeer peer;

    public ModulatorOutputScreen()
    {
        Provider = TestServiceProviderFactory.Create(services =>
        {
            services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => _ => new InMemorySyncStore());
            services.AddSingleton<TimeProvider>(time);
        });
        messages = Provider.GetRequiredService<FakeLatestMessages>();
        peer = Provider.GetRequiredService<SyncPeer>();
        // The peer can post after its test ends. Dispatcher.UIThread is then the dispatcher of the next test.
        var dispatcher = Dispatcher.UIThread;
        peer.SetDispatcher(action => dispatcher.Post(action));
        Provider.GetRequiredService<EngineMessages>().Attach(peer);
        peer.Start(SyncOptions.Defaults with { KeyPrefix = Prefix });
    }

    public IServiceProvider Provider { get; }

    // The window that was shown last.
    public Window Window { get; private set; } = null!;

    // The number of times that the Studio read a message of the engine.
    public int ReadCount => messages.ReadCount;

    public void Dispose()
    {
        windows.Dispose();
        peer.Stop();
        Provider.GetRequiredService<TempFolder>().Dispose();
    }

    public T Create<T>() => (T)(object)Provider.GetRequiredService<ControlFactory>().Create(typeof(T));

    // Adds an item to a list of a new layer of the project.
    public T AddToTheProject<T>(Func<Layer, PrefabManager> listOf)
    {
        var project = Provider.GetRequiredService<Project>();
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)project.CompositionManager.SelectedItem;
        composition.LayerManager.Edits.AddItem(typeof(Layer));
        var list = listOf((Layer)composition.LayerManager.SelectedItem);
        list.Edits.AddItem(typeof(T));
        Provider.GetRequiredService<ControlRegistry>().ActivateAll();
        return (T)(object)list.SelectedItem;
    }

    // Adds an LFO to the list and gives its output of the kind of the value to the value.
    public static LFOModulator Bind<T>(PrefabManager modulators, ModulatableValue<T> target) where T : struct
    {
        modulators.Edits.AddItem(typeof(LFOModulator));
        var modulator = (LFOModulator)modulators.ManagerData.Items[^1];
        target.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, OutputOf<T>(modulator)));
        return modulator;
    }

    // The bytes that the engine sends: its time and the values of the output.
    public void Receive<T>(LFOModulator modulator, T value) where T : struct
    {
        var payload = MessagePackSerialization.Serialize((1234.5, Spread.Create(value))).ToArray();
        messages.Set($"{Prefix}:modulators:ModulatorOutput:{modulator.ID}:{OutputOf<T>(modulator).Name}", new LatestMessage(payload, time.Now));
    }

    public void ShowWithContext(Control content)
    {
        var window = new Window { Content = content, Width = 500, Height = 1600 };
        WindowContext.SetContext(window, Provider.GetRequiredService<WindowContext>());
        Show(window);
    }

    public void Show(Window window)
    {
        Window = windows.Add(window);
        Window.Show();
        Dispatcher.UIThread.RunJobs();
    }

    // Avalonia paces the animation frames in real time, so a fixed number of ticks can hold no frame.
    public void RunFrames()
    {
        for (var frame = 0; frame < 2; frame++)
            RunOneFrame();
    }

    // A message of the engine is then too old.
    public void PassOneSecond() => time.Now += time.TimestampFrequency;

    public void SendHeldValues()
    {
        PassOneSecond();
        time.FireDueTimers();
        Dispatcher.UIThread.RunJobs();
    }

    // The peer stops first, because it closes its gate for the messages while it is not joined.
    public async Task<RecordingMessageSender> RecordMessages()
    {
        peer.Stop();
        await peer.Stopped;
        Dispatcher.UIThread.RunJobs();
        SendHeldValues();

        var messenger = Provider.GetRequiredService<ControlMessenger>();
        messenger.IsPeerGateClosed = false;
        var recorder = new RecordingMessageSender();
        messenger.Register(recorder);
        return recorder;
    }

    private static IModulatorOutput OutputOf<T>(LFOModulator modulator) where T : struct =>
        modulator.Outputs.Single(output => output is ModulatorOutput<T>);

    private void RunOneFrame()
    {
        var isDone = false;
        Window.RequestAnimationFrame(_ => isDone = true);
        var watch = Stopwatch.StartNew();
        while (!isDone)
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), "The window gave no animation frame.");
            Thread.Sleep(1);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }
    }
}
