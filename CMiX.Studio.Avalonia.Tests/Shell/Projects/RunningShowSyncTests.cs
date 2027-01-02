// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Projects;

// The box with a real peer on a store in memory: a start, a reconnect and a pull.
public class RunningShowSyncTests : IAsyncLifetime
{
    // Each start takes it.
    private WrappingSyncStore store = new(new InMemorySyncStore());

    private readonly List<bool> changes = [];
    private readonly IServiceProvider provider;
    private readonly SyncPeer peer;
    private readonly NetworkStatus status;
    private readonly RunningShow show;

    public RunningShowSyncTests()
    {
        provider = TestServiceProviderFactory.Create(services => services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => store));
        peer = provider.GetRequiredService<SyncPeer>();
        status = provider.GetRequiredService<NetworkStatus>();
        show = provider.GetRequiredService<RunningShow>();
        status.Attach();
        show.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(RunningShow.IsShown))
                changes.Add(show.IsShown);
        };
    }

    public Task InitializeAsync() => Task.CompletedTask;

    // A peer that still posts after its test can break the dispatcher of the next test.
    public async Task DisposeAsync()
    {
        status.Detach();
        peer.Stop();
        await peer.Stopped;
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Start_OnTheSameProject_IsNeverShown(bool isCheckSlow)
    {
        store.Replace(await StoreWithAsync(hasComposition: false));
        var held = new TaskCompletionSource();
        if (isCheckSlow)
            store.BeforeReadSnapshot = () => held.Task;

        StartPeer(provider);
        if (isCheckSlow)
            await WaitUntil(() => status.Engines.RunningCount == 1);
        held.SetResult();
        await WaitUntil(() => peer.IsJoined && status.Engines.RunningCount == 1);
        await ReadTwoTimesAsync();

        Assert.Empty(changes);
    }

    [AvaloniaFact]
    public async Task Start_OnAnotherProject_IsShown()
    {
        await StartNotInSyncAsync();

        Assert.Equal([true], changes);
    }

    [AvaloniaFact]
    public async Task Reconnect_NotJoinedAndNowTheSameProject_IsNeverShownAgain()
    {
        var old = await StartNotInSyncAsync();
        await LoseAsync(old);

        ReconnectTo(await StoreWithAsync(hasComposition: false));
        await WaitUntil(() => peer.IsJoined);
        await ReadTwoTimesAsync();

        Assert.Equal([true, false], changes);
    }

    [AvaloniaFact]
    public async Task Reconnect_NotJoinedAndStillAnotherProject_IsShownAtTheEnd()
    {
        var old = await StartNotInSyncAsync();
        await LoseAsync(old);

        ReconnectTo(old);
        await WaitUntil(() => show.IsShown);

        Assert.Equal([true, false, true], changes);
    }

    [AvaloniaFact]
    public async Task Restart_OnTheSameProject_IsNeverShownAgain()
    {
        await StartNotInSyncAsync();
        var same = await StoreWithAsync(hasComposition: false);

        peer.Stop();
        store = new WrappingSyncStore(same);
        StartPeer(provider);
        await WaitUntil(() => peer.IsJoined && status.Engines.RunningCount == 1);
        await ReadTwoTimesAsync();

        Assert.Equal([true, false], changes);
    }

    [AvaloniaFact]
    public async Task Reconnect_Joined_IsNeverShown()
    {
        var same = await StoreWithAsync(hasComposition: false);
        store.Replace(same);
        StartPeer(provider);
        await WaitUntil(() => peer.IsJoined && status.Engines.RunningCount == 1);
        await LoseAsync(same);

        ReconnectTo(same);
        await WaitUntil(() => peer.Phase == SyncPhase.Connected);
        await ReadTwoTimesAsync();

        Assert.Empty(changes);
    }

    // The engine keeps the newer show, so Load from engine would bring the older project to the wall.
    [AvaloniaFact]
    public async Task Reconnect_ToAnOlderProject_IsNeverShown()
    {
        var newer = await StoreWithAsync(hasComposition: false, startMilliseconds: 1000);
        store.Replace(newer);
        StartPeer(provider);
        await WaitUntil(() => peer.IsJoined && status.Engines.RunningCount == 1);
        await LoseAsync(newer);

        var older = await StoreWithAsync(hasComposition: true);
        await WriteEngineAsync(older, await ReadTailAsync(newer));
        ReconnectTo(older);
        await WaitUntil(() => peer.Phase == SyncPhase.NotInSync);
        await ReadTwoTimesAsync();

        Assert.Equal(1, status.Engines.RunningCount);
        Assert.Empty(changes);
    }

    [AvaloniaFact]
    public async Task Start_OnAnEmptyStoreWithAnEngineThatPlaysAShow_IsNeverShown()
    {
        var empty = new InMemorySyncStore();
        await empty.ConnectAsync(default);
        await WriteEngineAsync(empty, new StreamPosition(5, 0));
        store.Replace(empty);

        StartPeer(provider);
        await WaitUntil(() => peer.ErrorMessage == SyncPhaseText.ShowWithoutStore && status.Engines.RunningCount == 1);
        await ReadTwoTimesAsync();

        Assert.Equal(SyncPhase.NotInSync, peer.Phase);
        Assert.Empty(changes);
    }

    [AvaloniaFact]
    public async Task PullCommand_ThatEndsWell_ClosesThePageAndHidesTheBox()
    {
        await StartNotInSyncAsync();
        provider.GetRequiredService<UnsavedChanges>().MarkSaved();
        var page = provider.GetRequiredService<StartPage>();
        page.Open();

        page.RunningShow.PullCommand.Execute(null);
        await WaitUntil(() => !page.IsOpen && !show.IsShown);

        Assert.True(peer.IsJoined);
        Assert.Single(provider.GetRequiredService<Project>().CompositionManager.ManagerData.Items);
        Assert.Equal([true, false], changes);
    }

    private async Task<InMemorySyncStore> StartNotInSyncAsync()
    {
        var other = await StoreWithAsync(hasComposition: true);
        store.Replace(other);
        StartPeer(provider);
        await WaitUntil(() => show.IsShown);
        return other;
    }

    private async Task LoseAsync(InMemorySyncStore memory)
    {
        memory.SimulateDisconnect("The server is down.");
        await WaitUntil(() => peer.Phase == SyncPhase.Reconnecting && !show.IsShown);
    }

    private void ReconnectTo(InMemorySyncStore memory)
    {
        store.Replace(memory);
        memory.SimulateReconnect();
    }

    // A late box comes with the next readings.
    private async Task ReadTwoTimesAsync()
    {
        var readings = 0;
        void Count(object? sender, PeersListedEventArgs e) => readings++;
        peer.PeersListed += Count;
        await WaitUntil(() => readings >= 2);
        peer.PeersListed -= Count;
        Dispatcher.UIThread.RunJobs();
    }

    // A store with the project of a Studio that stopped, and one engine at its tail.
    private static async Task<InMemorySyncStore> StoreWithAsync(bool hasComposition, long startMilliseconds = 0)
    {
        var memory = new InMemorySyncStore(startMilliseconds);
        var writerProvider = TestServiceProviderFactory.Create(services => services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => memory));
        if (hasComposition)
            writerProvider.GetRequiredService<Project>().CompositionManager.Edits.AddItem(typeof(Composition));
        var writer = writerProvider.GetRequiredService<SyncPeer>();
        StartPeer(writerProvider);
        await WaitUntil(() => writer.IsJoined);
        writer.Stop();
        await writer.Stopped;
        await WriteEngineAsync(memory, await ReadTailAsync(memory));
        return memory;
    }

    private static async Task<StreamPosition> ReadTailAsync(InMemorySyncStore memory)
    {
        await memory.ConnectAsync(default);
        return await memory.ReadTailAsync();
    }

    private static Task WriteEngineAsync(InMemorySyncStore memory, StreamPosition position) =>
        memory.WritePeerAsync("wall", PeerInfoFields.Of("wall", "engine", position, null), TimeSpan.FromMinutes(5));

    private static void StartPeer(IServiceProvider provider)
    {
        var peer = provider.GetRequiredService<SyncPeer>();
        peer.Timings = SyncTimings.Default with { StoreCheckInterval = TimeSpan.FromMilliseconds(20) };
        peer.StartAsStudio(provider.GetRequiredService<ControlMessenger>(), action => Dispatcher.UIThread.Post(action), SyncOptions.Defaults);
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 1000 && !condition(); i++)
            await Task.Delay(10);
        Assert.True(condition());
    }
}
