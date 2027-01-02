// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Projects;

public class RunningShowQuestionTests : IAsyncLifetime
{
    private static readonly PeerInfo Engine = new("wall", "wall", "engine", "PC-WALL", StreamPosition.Zero, SyncProtocol.Version);

    private readonly InMemorySyncStore memory = new();
    private readonly WrappingSyncStore store;
    private readonly TaskCompletionSource held = new();
    private readonly IServiceProvider provider;
    private readonly SyncPeer peer;
    private readonly EngineList engines;
    private readonly FakeRunningShowPrompt prompt;

    public RunningShowQuestionTests()
    {
        store = new WrappingSyncStore(memory);
        provider = TestServiceProviderFactory.Create(services => services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => store));
        peer = provider.GetRequiredService<SyncPeer>();
        engines = provider.GetRequiredService<NetworkStatus>().Engines;
        prompt = provider.GetRequiredService<FakeRunningShowPrompt>();
    }

    public Task InitializeAsync() => Task.CompletedTask;

    // A peer that still posts after its test can break the dispatcher of the next test.
    public async Task DisposeAsync()
    {
        held.TrySetResult();
        peer.Stop();
        await peer.Stopped;
    }

    [AvaloniaFact]
    public async Task ConfirmAsync_APeerThatNeverJoined_DoesNotAsk()
    {
        Assert.Null(engines.RunningCount);
        Assert.False(await Asks());

        Read(Engine);
        Assert.Equal(1, engines.RunningCount);
        Assert.False(await Asks());
    }

    [AvaloniaFact]
    public async Task ConfirmAsync_AJoinedPeer_AsksUnlessNoEngineRuns()
    {
        Start();
        await WaitUntil(() => peer.IsJoined);

        Assert.Null(engines.RunningCount);
        Assert.True(await Asks());

        Read();
        Assert.Equal(0, engines.RunningCount);
        Assert.False(await Asks());

        Read(Engine);
        Assert.Equal(1, engines.RunningCount);
        Assert.True(await Asks());
    }

    [AvaloniaFact]
    public async Task ConfirmAsync_AnOutageAfterAJoin_Asks()
    {
        Start();
        await WaitUntil(() => peer.IsJoined);

        memory.SimulateDisconnect("The server is down.");
        await WaitUntil(() => peer.Phase == SyncPhase.Reconnecting);

        Assert.True(await Asks());
    }

    [AvaloniaFact]
    public async Task ConfirmAsync_TheCheckAtTheStart_Asks()
    {
        store.BeforeReadTail = () => held.Task;
        store.BeforeReadSnapshot = () => held.Task;
        Start();
        await WaitUntil(() => peer.Phase == SyncPhase.Checking);

        Assert.False(peer.IsJoined);
        Assert.True(await Asks());
    }

    [AvaloniaFact]
    public async Task ConfirmAsync_AnEditThatIsNotAppliedYet_Asks()
    {
        store.BeforeReadBlocking = () => held.Task;
        Start();
        await WaitUntil(() => peer.IsJoined);

        await memory.AppendAsync([0]);
        await WaitUntil(() => peer.TailId != peer.LastAppliedId);

        Assert.False(peer.IsInSync);
        Assert.True(await Asks());
    }

    [AvaloniaFact]
    public async Task ConfirmAsync_TheUserAgrees_IsTrue()
    {
        Start();
        await WaitUntil(() => peer.IsJoined);
        prompt.Answer = true;

        Assert.True(await QuestionOf().ConfirmAsync("Open it?", "Open"));
        Assert.Equal(["Open it? [Open]"], prompt.Asked);
    }

    // The user answers Cancel, so only a question that does not come gives true.
    private async Task<bool> Asks()
    {
        prompt.Asked.Clear();
        var isConfirmed = await QuestionOf().ConfirmAsync("Open it?", "Open");
        Assert.Equal(prompt.Asked.Count == 0, isConfirmed);
        return !isConfirmed;
    }

    private RunningShowQuestion QuestionOf() => provider.GetRequiredService<RunningShowQuestion>();

    private void Read(params PeerInfo[] peers) => engines.AddReading(new PeersListedEventArgs(peers, StreamPosition.Zero));

    private void Start()
    {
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
