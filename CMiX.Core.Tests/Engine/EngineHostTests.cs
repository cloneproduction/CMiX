using System.Diagnostics;
using CMiX.Core.Compositing;
using CMiX.Core.DependencyInjection;
using CMiX.Core.Engine;
using CMiX.Core.Engine.Machine;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.LiveValues;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Store;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Core.Tests.Support.SyncWaits;

namespace CMiX.Core.Tests.Engine;

// The start of an engine through EngineHost and SyncPeerStartup, with and without a queue, and the start of a studio.
public class EngineHostTests
{
    private static SyncOptions EngineOptions => SyncOptions.Defaults with { PeerName = "Engine" };

    // A host with the real graph and an in-memory store, so no test connects to Redis.
    private static EngineHost CreateHost(InMemorySyncStore store) => CreateHost(store, new FakeLatestMessages());

    private static EngineHost CreateHost(InMemorySyncStore store, FakeLatestMessages messages)
        => CreateHost(store, messages, new FakeGraphicsCard(), TimeProvider.System);

    private static EngineHost CreateHost(InMemorySyncStore store, FakeLatestMessages messages, FakeGraphicsCard card, TimeProvider time) => new(services =>
    {
        services.AddSingleton(time);
        services.AddSingleton<ILatestMessages>(messages);
        services.AddSingleton<IGraphicsCard>(card);
        services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => _ => store);
        services.AddSingleton(provider =>
        {
            var peer = ActivatorUtilities.CreateInstance<SyncPeer>(provider);
            peer.Timings = Fast;
            return peer;
        });
    });

    // A provider with the real graph and an in-memory store, so no test connects to Redis.
    private static IServiceProvider CreateProvider(InMemorySyncStore store)
    {
        var services = new ServiceCollection().AddCMiXCore();
        services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => _ => store);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void ServiceProvider_BeforeStart_IsNull()
    {
        using var host = CreateHost(new InMemorySyncStore());

        Assert.Null(host.ServiceProvider);
        Assert.Null(host.MainloopQueue);
    }

    [Fact]
    public void Start_OfAHost_GivesTheProviderAndTheQueue()
    {
        using var host = CreateHost(new InMemorySyncStore());

        host.Start(EngineOptions);

        Assert.NotNull(host.ServiceProvider.GetRequiredService<SyncPeer>());
        Assert.NotNull(host.MainloopQueue);
    }

    [Fact]
    public void Start_OfAHost_StartsThePeerWithTheGivenOptions()
    {
        using var host = CreateHost(new InMemorySyncStore());

        host.Start(EngineOptions);

        Assert.Equal(EngineOptions, host.ServiceProvider.GetRequiredService<SyncPeer>().Options);
    }

    [Fact]
    public void Start_OfTheHost_ActivatesTheProject()
    {
        using var host = CreateHost(new InMemorySyncStore());

        host.Start(EngineOptions);

        var project = host.ServiceProvider.GetRequiredService<Project>();
        Assert.True(project.Name.IsActive);
        Assert.True(project.Hidden.IsActive);
        Assert.True(project.Solo.IsActive);
    }

    [Fact]
    public void Start_Twice_Throws()
    {
        using var host = CreateHost(new InMemorySyncStore());
        host.Start(EngineOptions);

        Assert.Throws<InvalidOperationException>(() => host.Start(EngineOptions));
    }

    [Fact]
    public void Start_WithAReadBatch_SetsTheReadBatchOfThePeer()
    {
        using var custom = CreateHost(new InMemorySyncStore());
        using var standard = CreateHost(new InMemorySyncStore());

        custom.Start(EngineOptions, readBatch: 64);
        standard.Start(EngineOptions);

        Assert.Equal(64, custom.ServiceProvider.GetRequiredService<SyncPeer>().ReadBatch);
        Assert.Equal(256, standard.ServiceProvider.GetRequiredService<SyncPeer>().ReadBatch);
    }

    [Theory]
    [InlineData(typeof(LFOModulator))]
    [InlineData(typeof(CurveModulator))]
    [InlineData(typeof(StepModulator))]
    [InlineData(typeof(RandomModulator))]
    public void Create_AModulatorInTheEngine_StartsNoMessages(Type type)
    {
        var messages = new FakeLatestMessages();
        using var host = CreateHost(new InMemorySyncStore(), messages);
        host.Start(EngineOptions);

        var modulator = (TimedModulatorBase)host.ServiceProvider.GetRequiredService<ControlFactory>().Create(type);
        modulator.Timing.Timebase.Value = Timebase.Seconds;
        modulator.PlayheadAt(1000);

        Assert.Empty(messages.StartedOptions);
        Assert.Equal(0, messages.ReadCount);
    }

    [Fact]
    public async Task Start_WithAQueue_AppliesNothingUntilTheQueueDrains()
    {
        var store = new InMemorySyncStore();
        await WriteProjectSnapshotAsync(store);
        using var host = CreateHost(store);

        host.Start(EngineOptions);
        await WaitUntilAsync(() => host.MainloopQueue.Count > 0);
        await SettleAsync();
        var peer = host.ServiceProvider.GetRequiredService<SyncPeer>();

        Assert.False(peer.IsJoined);
        Assert.True(host.MainloopQueue.Count > 0);

        await JoinAsync(peer, host.MainloopQueue);

        Assert.Single(host.ServiceProvider.GetRequiredService<Project>().CompositionManager.ManagerData.Items);
    }

    [Fact]
    public async Task Dispose_StopsThePeerFast_AndClosesTheQueue()
    {
        var store = new InMemorySyncStore();
        await WriteProjectSnapshotAsync(store);
        var host = CreateHost(store);
        host.Start(EngineOptions);
        var queue = host.MainloopQueue;
        var peer = host.ServiceProvider.GetRequiredService<SyncPeer>();
        await JoinAsync(peer, queue);

        host.Dispose();

        var finished = await Task.WhenAny(peer.Stopped, Task.Delay(1000));
        Assert.Same(peer.Stopped, finished);

        var ran = false;
        queue.Post(() => ran = true);
        Assert.True(ran);
    }

    [Fact]
    public void Dispose_BeforeStart_DoesNothing()
    {
        var host = CreateHost(new InMemorySyncStore());

        host.Dispose();
        host.Dispose();
    }

    [Fact]
    public void Dispose_Twice_DoesNothing()
    {
        var host = CreateHost(new InMemorySyncStore());
        host.Start(EngineOptions);

        host.Dispose();
        host.Dispose();
    }

    // The report in the key of this engine. Null before the first write.
    private static async Task<EngineReport> ReportOfAsync(EngineHost host, InMemorySyncStore store)
    {
        // A start connects the store in the background.
        if (!store.IsConnected)
            return null;

        var peerId = host.ServiceProvider.GetRequiredService<SyncPeer>().PeerID.ToString();
        var peers = await store.ListPeersAsync();
        return peers.FirstOrDefault(peer => peer.PeerID == peerId)?.Report;
    }

    // Drains as the patch does, until the key holds the expected report.
    private static async Task<EngineReport> DrainUntilReportAsync(EngineHost host, InMemorySyncStore store, Func<EngineReport, bool> isExpected)
    {
        var watch = Stopwatch.StartNew();
        while (true)
        {
            host.MainloopQueue.Drain();
            var report = await ReportOfAsync(host, store);
            if (report is not null && isExpected(report))
                return report;

            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"The last report is {report}.");
            await Task.Delay(10);
        }
    }

    private static async Task<InMemorySyncStore> ConnectedStoreAsync()
    {
        var store = new InMemorySyncStore();
        await store.ConnectAsync(default);
        return store;
    }

    [Fact]
    public async Task Drain_OfAStartedHost_ReportsTheFramesAndTheMachine()
    {
        var store = await ConnectedStoreAsync();
        using var host = CreateHost(store);
        host.Start(EngineOptions);

        var report = await DrainUntilReportAsync(host, store,
            report => report.FramesPerSecond > 0 && report.GpuPercent is not null && report.CpuPercent is not null);

        Assert.False(report.IsPrimary);
        Assert.True(report.SlowestFrame > 0);
        Assert.Equal(29, report.GpuPercent);
        Assert.Equal(2000, report.VramUsed);
        Assert.Equal(12000, report.VramTotal);
        Assert.InRange(report.CpuPercent.Value, 0, 100);
    }

    [Fact]
    public async Task IsPrimary_BeforeStart_IsInTheReportAndStaysOverANewStart()
    {
        var store = await ConnectedStoreAsync();
        using var host = CreateHost(store);
        Assert.False(host.IsPrimary);
        host.IsPrimary = true;

        for (var start = 1; start <= 2; start++)
        {
            host.Start(EngineOptions);
            await DrainUntilReportAsync(host, store, report => report.IsPrimary);

            await StopAsync(host);
            Assert.True(host.IsPrimary);
        }
    }

    [Fact]
    public async Task IsPrimary_ChangedWhileTheEngineRuns_ChangesTheReport()
    {
        var store = await ConnectedStoreAsync();
        using var host = CreateHost(store);
        host.Start(EngineOptions);
        await DrainUntilReportAsync(host, store, report => !report.IsPrimary);

        for (var round = 1; round <= 2; round++)
        {
            host.IsPrimary = true;
            await DrainUntilReportAsync(host, store, report => report.IsPrimary);

            host.IsPrimary = false;
            await DrainUntilReportAsync(host, store, report => !report.IsPrimary);
        }
    }

    [Fact]
    public async Task Start_AfterADispose_CountsFromNewAndFreesTheCardEachTime()
    {
        var store = await ConnectedStoreAsync();
        var card = new FakeGraphicsCard();
        var time = new FakeTimeProvider();
        using var host = CreateHost(store, new FakeLatestMessages(), card, time);

        for (var start = 1; start <= 2; start++)
        {
            host.Start(EngineOptions);

            // The clock stands still, so numbers here would be those of the earlier start.
            var first = await DrainUntilReportAsync(host, store, report => report.GpuPercent is not null);
            Assert.Null(first.FramesPerSecond);

            time.Now += time.TimestampFrequency;
            await DrainUntilReportAsync(host, store, report => report.FramesPerSecond > 0);
            Assert.Equal(start - 1, card.Frees);

            await StopAsync(host);
            await WaitUntilAsync(() => card.Frees == start);
        }

        var reads = card.Reads;
        await SettleAsync();
        Assert.Equal(reads, card.Reads);
        Assert.False(card.HasOverlap);
    }

    // Waits for the end of the peer: it closes the store, and the next start uses the same store.
    private static async Task StopAsync(EngineHost host)
    {
        var peer = host.ServiceProvider.GetRequiredService<SyncPeer>();
        host.Dispose();
        await peer.Stopped.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task StartAsEngineInline_ProjectInTheStore_AppliesInline()
    {
        var store = new InMemorySyncStore();
        await WriteProjectSnapshotAsync(store);
        var provider = CreateProvider(store);
        using var peer = provider.GetRequiredService<SyncPeer>();
        peer.Timings = Fast;

        peer.StartAsEngineInline(EngineOptions);
        await WaitUntilAsync(() => peer.IsJoined);

        Assert.Single(provider.GetRequiredService<Project>().CompositionManager.ManagerData.Items);
    }

    [Fact]
    public void StartAsStudio_OfAPeer_MakesItAWriterThatListsPeersAndCompacts()
    {
        var provider = CreateProvider(new InMemorySyncStore());
        using var peer = provider.GetRequiredService<SyncPeer>();
        peer.Timings = Fast;

        peer.StartAsStudio(provider.GetRequiredService<ControlMessenger>(), action => action(), EngineOptions);

        Assert.True(peer.IsWriter);
        Assert.True(peer.ListPeersEnabled);
        Assert.True(peer.CompactionEnabled);
        Assert.Equal("studio", peer.Options.Role);
    }
}
