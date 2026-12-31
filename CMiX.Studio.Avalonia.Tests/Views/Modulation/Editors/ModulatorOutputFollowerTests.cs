// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Store;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using Microsoft.Extensions.DependencyInjection;
using VL.Lib.Collections;
using VL.Serialization.MessagePack;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Editors;

// The follower gives a plain control the values of the engine. The peer runs on a store in memory, and the messages are a fake.
public sealed class ModulatorOutputFollowerTests : IDisposable
{
    private const string Prefix = "cmix:test:follower";

    private readonly TestWindows windows = new();
    private readonly FakeTimeProvider time = new();
    private readonly IServiceProvider provider;
    private readonly FakeLatestMessages messages;
    private readonly SyncPeer peer;
    private readonly Blur blur;
    private readonly VideoPlayer player;
    private readonly Border control = new();
    private readonly Window window;

    public ModulatorOutputFollowerTests()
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

        var factory = provider.GetRequiredService<ControlFactory>();
        blur = (Blur)factory.Create(typeof(Blur));
        player = (VideoPlayer)factory.Create(typeof(VideoPlayer));
        window = windows.Add(new Window { Width = 400, Height = 100 });
        WindowContext.SetContext(window, provider.GetRequiredService<WindowContext>());
        window.Show();
    }

    public void Dispose()
    {
        windows.Dispose();
        peer.Stop();
        provider.GetRequiredService<TempFolder>().Dispose();
    }

    [AvaloniaFact]
    public void Frame_AWholeNumberWithAFreshOutput_ShowsTheOutput()
    {
        var modulator = Bind(blur.ModulatorManager, blur.Samples);
        var shown = Follow(blur.Samples);

        foreach (var number in new[] { 7, -3 })
        {
            Receive(modulator, number);
            RunFrames();

            Assert.Equal(number, shown[^1]);
        }
    }

    [AvaloniaFact]
    public void Frame_AnOnOrOffWithAFreshOutput_ShowsTheOutput()
    {
        var modulator = Bind(player.ModulatorManager, player.Playing);
        var shown = Follow(player.Playing);

        foreach (var isOn in new[] { true, false, true })
        {
            Receive(modulator, isOn);
            RunFrames();

            Assert.Equal(isOn, shown[^1]);
        }
    }

    [AvaloniaFact]
    public void Frame_AValueWithNoModulator_ReadsNothing()
    {
        var shown = Follow(blur.Samples);

        RunFrames();

        Assert.Equal(0, messages.ReadCount);
        Assert.All(shown, played => Assert.Null(played));
    }

    [AvaloniaFact]
    public void Frame_AValueOfAnotherKind_ReadsNothing()
    {
        Receive(Bind(blur.ModulatorManager, blur.Samples), 7);
        var shown = Follow<bool>(blur.Samples);

        RunFrames();

        Assert.Equal(0, messages.ReadCount);
        Assert.All(shown, played => Assert.Null(played));
    }

    [AvaloniaFact]
    public void Content_TheControlLeavesTheWindowAndComesBack_LeavesTheValueThenFollowsAgain()
    {
        var modulator = Bind(blur.ModulatorManager, blur.Samples);
        var shown = Follow(blur.Samples);

        foreach (var number in new[] { 7, 9 })
        {
            Receive(modulator, number);
            RunFrames();
            Assert.Equal(number, shown[^1]);

            window.Content = null;
            Assert.Null(shown[^1]);
            var reads = messages.ReadCount;
            var calls = shown.Count;
            modulator = Bind(blur.ModulatorManager, blur.Samples);
            RunFrames();
            Assert.Equal(reads, messages.ReadCount);
            Assert.Equal(calls, shown.Count);

            window.Content = control;
            Receive(modulator, number + 1);
            RunFrames();
            Assert.Equal(number + 1, shown[^1]);
        }
    }

    // Shows the control in the window. The list holds each value that the follower gives.
    private List<T?> Follow<T>(ModulatableValue<T> value) where T : struct => Follow<T>((object)value);

    private List<T?> Follow<T>(object context) where T : struct
    {
        var shown = new List<T?>();
        new ModulatorOutputFollower<T>(control, shown.Add);
        control.DataContext = context;
        window.Content = control;
        Dispatcher.UIThread.RunJobs();
        return shown;
    }

    private static LFOModulator Bind<T>(PrefabManager manager, ModulatableValue<T> target)
    {
        manager.AddItem(typeof(LFOModulator));
        var modulator = (LFOModulator)manager.ManagerData.Items[^1];
        target.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, OutputOf<T>(modulator)));
        return modulator;
    }

    private static IModulatorOutput OutputOf<T>(LFOModulator modulator) =>
        modulator.Outputs.Single(output => output is ModulatorOutput<T>);

    // The bytes that the engine sends: its time and the values of the output.
    private void Receive<T>(LFOModulator modulator, T value)
    {
        var payload = MessagePackSerialization.Serialize((1234.5, Spread.Create(value))).ToArray();
        messages.Set($"{Prefix}:modulators:ModulatorOutput:{modulator.ID}:{OutputOf<T>(modulator).Name}", new LatestMessage(payload, time.Now));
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
        window.RequestAnimationFrame(_ => isDone = true);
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
