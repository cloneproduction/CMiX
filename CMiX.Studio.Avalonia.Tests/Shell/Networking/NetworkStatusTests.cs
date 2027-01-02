// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Specialized;
using System.Diagnostics;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.LiveValues;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Networking;

// The clock moves only when a test moves it. The peer runs on an in-memory store, and a short interval makes its readings come fast.
public class NetworkStatusTests : IAsyncLifetime
{
    private const int FirstPort = 7001;
    private const int OtherPort = 7002;

    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    private readonly FakeTimeProvider time = new();

    // The data of each Redis, by its port. A run closes its store, and the next run wraps the same data.
    private readonly Dictionary<int, InMemorySyncStore> memories = [];
    private readonly Dictionary<int, WrappingSyncStore> stores = [];
    private readonly IServiceProvider provider;
    private readonly SyncPeer peer;
    private readonly NetworkStatus status;

    public NetworkStatusTests()
    {
        provider = TestServiceProviderFactory.Create(services =>
        {
            services.AddSingleton<TimeProvider>(time);
            services.AddSingleton<Func<SyncOptions, ISyncStore>>(_ => options => StoreOf(options.Port));
        });
        peer = provider.GetRequiredService<SyncPeer>();
        status = provider.GetRequiredService<NetworkStatus>();
    }

    public Task InitializeAsync() => Task.CompletedTask;

    // A peer that still posts after its test can break the dispatcher of the next test.
    public async Task DisposeAsync()
    {
        status.Detach();
        peer.Stop();
        await peer.Stopped;
        TestServiceProviderFactory.RemoveSettingsFolderOf(provider.GetRequiredService<SettingsFile<ConnectionSettings>>());
        provider.GetRequiredService<TempFolder>().Dispose();
    }

    private WrappingSyncStore StoreOf(int port)
    {
        if (!memories.ContainsKey(port))
            memories[port] = new InMemorySyncStore();

        stores[port] = new WrappingSyncStore(memories[port]);
        return stores[port];
    }

    // An engine at the end of the stream, on a machine of its own.
    private static PeerInfo Engine(string name) => new(name, name, "engine", "PC-" + name, StreamPosition.Zero, SyncProtocol.Version)
    {
        Report = new EngineReport { FramesPerSecond = 60 }
    };

    private static PeerInfo PrimaryEngine(string name) => Engine(name) with { Report = new EngineReport { IsPrimary = true } };

    private static PeerInfo FrozenEngine(string name) => Engine(name) with { Report = new EngineReport { FramesPerSecond = 0, SlowestFrame = 20000 } };

    private void Wait(TimeSpan span) => time.Now += (long)(span.TotalSeconds * time.TimestampFrequency);

    private void TickFor(int seconds)
    {
        for (var second = 0; second < seconds; second++)
        {
            Wait(Second);
            status.Tick();
        }
    }

    // One reading at its time, with no peer. The end of the stream moves with each reading, and an engine at zero does not follow it.
    private void Read(StreamPosition tail, params PeerInfo[] engines)
    {
        TickFor(2);
        status.AddReading(new PeersListedEventArgs(engines, tail));
        status.Tick();
    }

    private void Read(params PeerInfo[] engines) => Read(StreamPosition.Zero, engines);

    // The engines that are late stay at zero. The others are at the end.
    private void ReadLate(int readings, params PeerInfo[] engines)
    {
        for (var reading = 0; reading < readings; reading++)
            Read(new StreamPosition(1000, 0), engines);
    }

    private static PeerInfo AtTheEnd(PeerInfo engine) => engine with { LastAppliedId = new StreamPosition(1000, 0) };

    private EngineState StateOf(string name) => status.Engines.Rows.Single(row => row.Name == name).State;

    private string[] ShownProblems() => status.Problems.Select(problem => problem.Text).ToArray();

    private NetworkProblem Problem(NetworkProblemKind kind) => Assert.Single(status.Problems, problem => problem.Kind == kind);

    private static SyncOptions OptionsOf(int port) =>
        SyncOptions.Defaults with { Ip = "10.0.0.5", Port = port, Database = 2, User = "operator", KeyPrefix = "cmix:test-networkstatus", Role = "studio" };

    private void StartPeer()
    {
        peer.Timings = SyncTimings.Default with { StoreCheckInterval = TimeSpan.FromMilliseconds(20), RetryDelay = TimeSpan.FromMilliseconds(10) };
        peer.StartAsStudio(provider.GetRequiredService<ControlMessenger>(), action => Dispatcher.UIThread.Post(action), OptionsOf(FirstPort));
        status.Attach();
    }

    // The project of the Studio is the first message.
    private async Task StartInSyncAsync()
    {
        StartPeer();
        await UntilAsync(() => status.SyncText == "In sync" && status.ResponseText.EndsWith(" ms") && peer.SentMessages > 0);
    }

    private static async Task UntilAsync(Func<bool> condition)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), "The condition did not come.");
            await Task.Delay(5);
        }
    }

    private Task WriteEngineAsync(int port, string name) =>
        memories[port].WritePeerAsync(name, PeerInfoFields.Of(name, "engine", StreamPosition.Zero, new EngineReport { IsPrimary = true }), TimeSpan.FromMinutes(5));

    // The key ends at once. The clock moves with each look, because two readings at one time are one reading for the list.
    private async Task RemoveEngineAsync(int port, string name)
    {
        await memories[port].WritePeerAsync(name, PeerInfoFields.Of(name, "engine", StreamPosition.Zero, null), TimeSpan.Zero);
        await UntilAsync(() =>
        {
            Wait(TimeSpan.FromMilliseconds(1));
            return status.Engines.Rows[0].State != EngineState.Running;
        });
    }

    // The peer posts the change of its count, as in the Studio.
    private void SendEdits(int count)
    {
        for (var edit = 0; edit < count; edit++)
            peer.SendMessage(new MessageValueChanged());
        Dispatcher.UIThread.RunJobs();
    }

    // Each line of the Log, with its level. The Log counts an entry that comes again at once.
    private string[] Lines() =>
        provider.GetRequiredService<Log>().All.SelectMany(entry => Enumerable.Repeat($"{entry.Level}: {entry.Text}", entry.Count)).ToArray();

    private void AssertNoProblem() => Assert.Empty(ShownProblems());

    // The table "What the owner sees" of the plan.

    [AvaloniaFact]
    public async Task Facts_WhenAllIsGood_ShowTheNumbersAndNoProblem()
    {
        await StartInSyncAsync();
        await WriteEngineAsync(FirstPort, "DL-WALL-01");
        await UntilAsync(() => status.EnginesText == "1 running");

        AssertNoProblem();
        Assert.False(status.CanResolveSync);
        Assert.Equal("10.0.0.5:7001", status.RedisText);
        Assert.Equal("2", status.DatabaseText);
        Assert.Equal("operator", status.UserText);
        Assert.False(status.IsResponseMissing);
        Assert.False(status.Traffic.IsSentWaiting);
    }

    [AvaloniaFact]
    public void Problems_WithLateEngines_ShowTheNameOfOneAndTheNumberOfMore()
    {
        ReadLate(5, AtTheEnd(PrimaryEngine("DL-WALL-01")), Engine("DL-WALL-08"), AtTheEnd(Engine("DL-WALL-09")));

        Assert.Equal(["1 late: DL-WALL-08"], ShownProblems());
        var late = Problem(NetworkProblemKind.Late);
        Assert.Equal("1 late", late.ShortText);
        Assert.False(late.IsDanger);
        Assert.Equal("DL-WALL-08", late.Target?.Name);
        Assert.Equal("3 running", status.EnginesText);

        ReadLate(5, AtTheEnd(PrimaryEngine("DL-WALL-01")), Engine("DL-WALL-08"), Engine("DL-WALL-09") with { LastAppliedId = new StreamPosition(1, 0) });
        Assert.Equal(["2 late"], ShownProblems());
        Assert.Same(late, Problem(NetworkProblemKind.Late));
        Assert.Equal("2 late", late.ShortText);
        Assert.Equal("DL-WALL-08", late.Target?.Name);
    }

    [AvaloniaFact]
    public void Problems_WithLostEngines_ShowTheNameOfOneAndTheNumberOfMore()
    {
        Read(PrimaryEngine("DL-WALL-01"), Engine("DL-WALL-22"), Engine("DL-WALL-23"));
        Assert.Equal("3 running", status.EnginesText);
        AssertNoProblem();

        Read(PrimaryEngine("DL-WALL-01"), Engine("DL-WALL-22"));
        Assert.Equal(["1 lost: DL-WALL-23"], ShownProblems());
        Assert.Equal("1 lost", Problem(NetworkProblemKind.Lost).ShortText);
        Assert.True(Problem(NetworkProblemKind.Lost).IsDanger);
        Assert.Equal("DL-WALL-23", Problem(NetworkProblemKind.Lost).Target?.Name);
        Assert.Equal("2 running", status.EnginesText);

        Read(PrimaryEngine("DL-WALL-01"));
        Assert.Equal(["2 lost"], ShownProblems());
        Assert.Equal("1 running", status.EnginesText);

        Read(PrimaryEngine("DL-WALL-01"), Engine("DL-WALL-22"), Engine("DL-WALL-23"));
        AssertNoProblem();
    }

    [AvaloniaFact]
    public void Problems_OfAnEngineWithTheNameOfAnother_ShowItsMachine()
    {
        var first = PrimaryEngine("DL-WALL-01");
        var second = Engine("DL-WALL-01") with { PeerID = "second", Host = "PC-12" };
        Read(first, second);

        Read(first);

        Assert.Equal(["1 lost: DL-WALL-01 (PC-12)"], ShownProblems());
    }

    [AvaloniaFact]
    public void Problems_WithNoPrimary_SaySo()
    {
        Read(Engine("DL-WALL-01"), Engine("DL-WALL-02"));

        Assert.Equal(["No primary"], ShownProblems());
        Assert.True(status.IsPrimaryMissing);
        Assert.False(Problem(NetworkProblemKind.Primary).IsDanger);
        Assert.Null(Problem(NetworkProblemKind.Primary).Target);
        Assert.Equal("2 running", status.EnginesText);
    }

    [AvaloniaFact]
    public void Problems_WithNoEngine_SayNothingOfThePrimary()
    {
        status.Tick();
        AssertNoProblem();
        Assert.Equal("Unknown", status.EnginesText);
        Assert.Equal("Unknown", status.NoPrimaryText);

        Read();
        AssertNoProblem();
        Assert.Equal("No primary", status.NoPrimaryText);
        Assert.False(status.IsPrimaryMissing);
        Assert.Equal("0 running", status.EnginesText);

        Read(Engine("DL-WALL-01"));
        Read();
        Assert.Equal(["1 lost: DL-WALL-01"], ShownProblems());
    }

    [AvaloniaFact]
    public void Problems_WithTwoPrimaries_ShowTheirNames()
    {
        Read(Engine("DL-WALL-03"), PrimaryEngine("DL-WALL-02"), PrimaryEngine("DL-WALL-01"));

        Assert.Equal(["2 primaries: DL-WALL-01, DL-WALL-02"], ShownProblems());
        Assert.Equal("2 primaries", Problem(NetworkProblemKind.Primary).ShortText);
        Assert.False(Problem(NetworkProblemKind.Primary).IsDanger);
        Assert.Equal("DL-WALL-01", Problem(NetworkProblemKind.Primary).Target?.Name);
    }

    [AvaloniaFact]
    public void Problems_WhenThePrimaryIsLost_SayNoPrimaryOnlyAfterItIsRemoved()
    {
        for (var round = 1; round <= 2; round++)
        {
            Read(PrimaryEngine("DL-WALL-01"), Engine("DL-WALL-02"));
            Read(Engine("DL-WALL-02"));
            Assert.Equal(["1 lost: DL-WALL-01"], ShownProblems());
            Assert.Equal("1 running", status.EnginesText);

            status.RemoveLostCommand.Execute(status.Engines.Primary);

            Assert.Equal(["No primary"], ShownProblems());
        }
    }

    [AvaloniaFact]
    public void Problems_WithEnginesOfAnotherVersion_ShowTheNameOfOneAndTheNumberOfMore()
    {
        var other = Engine("DL-WALL-12") with { Protocol = SyncProtocol.Version + 1 };
        Read(PrimaryEngine("DL-WALL-01"), other);
        Assert.Equal(["1 other version: DL-WALL-12"], ShownProblems());
        Assert.False(Problem(NetworkProblemKind.OtherVersion).IsDanger);
        Assert.Equal("DL-WALL-12", Problem(NetworkProblemKind.OtherVersion).Target?.Name);
        Assert.Equal("2 running", status.EnginesText);

        Read(PrimaryEngine("DL-WALL-01"), other, Engine("DL-WALL-13") with { Protocol = SyncProtocol.Version + 1 });
        Assert.Equal(["2 other version"], ShownProblems());
    }

    [AvaloniaFact]
    public void Problems_WithFrozenEngines_ShowTheNameOfOneAndTheNumberOfMore()
    {
        for (var round = 1; round <= 2; round++)
        {
            Read(PrimaryEngine("DL-WALL-01"), FrozenEngine("DL-WALL-07"), Engine("DL-WALL-08"));
            Assert.Equal(["1 frozen: DL-WALL-07"], ShownProblems());
            Assert.False(Problem(NetworkProblemKind.Frozen).IsDanger);
            Assert.Equal("DL-WALL-07", Problem(NetworkProblemKind.Frozen).Target?.Name);

            Read(PrimaryEngine("DL-WALL-01"), FrozenEngine("DL-WALL-07"), FrozenEngine("DL-WALL-08"));
            Assert.Equal(["2 frozen"], ShownProblems());

            Read(PrimaryEngine("DL-WALL-01"), Engine("DL-WALL-07"), Engine("DL-WALL-08"));
            Assert.Empty(ShownProblems());
        }
    }

    [AvaloniaFact]
    public void Problems_OfAllKinds_ComeInTheirOrder()
    {
        var other = Engine("DL-WALL-12") with { Protocol = SyncProtocol.Version + 1 };
        var primaries = new[] { AtTheEnd(PrimaryEngine("DL-WALL-01")), AtTheEnd(PrimaryEngine("DL-WALL-02")) };
        ReadLate(5, [.. primaries, Engine("DL-WALL-08"), other, AtTheEnd(Engine("DL-WALL-23"))]);
        Assert.Equal(["1 late: DL-WALL-08", "1 other version: DL-WALL-12", "2 primaries: DL-WALL-01, DL-WALL-02"], ShownProblems());

        ReadLate(1, [.. primaries, Engine("DL-WALL-08"), other, FrozenEngine("DL-WALL-07")]);
        peer.ErrorMessage = "The project is broken.";
        status.Tick();

        Assert.Equal(["Sync error", "1 lost: DL-WALL-23", "1 frozen: DL-WALL-07", "1 late: DL-WALL-08", "1 other version: DL-WALL-12", "2 primaries: DL-WALL-01, DL-WALL-02"], ShownProblems());
    }

    [AvaloniaFact]
    public void Problems_WhenOnlyAnotherOneChanges_KeepTheirObjects()
    {
        Read(PrimaryEngine("DL-WALL-01"), Engine("DL-WALL-02"), Engine("DL-WALL-03"));
        Read(PrimaryEngine("DL-WALL-01"), Engine("DL-WALL-02"));
        var lost = Problem(NetworkProblemKind.Lost);
        var changes = new List<NotifyCollectionChangedAction>();
        status.Problems.CollectionChanged += (_, e) => changes.Add(e.Action);

        Read(Engine("DL-WALL-01"), Engine("DL-WALL-02"));
        Read(Engine("DL-WALL-01"), Engine("DL-WALL-02"));
        Read(PrimaryEngine("DL-WALL-01"), Engine("DL-WALL-02"));

        Assert.Equal([NotifyCollectionChangedAction.Add, NotifyCollectionChangedAction.Remove], changes);
        Assert.Same(lost, Assert.Single(status.Problems));
    }

    // The primary is above the list, so it is the first one on the screen.
    [AvaloniaFact]
    public void Target_OfTwoLostEngines_IsTheFirstOneOnTheScreen()
    {
        Read(Engine("A"), PrimaryEngine("B"), Engine("C"), Engine("D"));
        Read(Engine("D"));
        Assert.Equal("B", Problem(NetworkProblemKind.Lost).Target?.Name);

        status.RemoveLostCommand.Execute(status.Engines.Primary);
        Assert.Equal("A", Problem(NetworkProblemKind.Lost).Target?.Name);

        status.Engines.Slots.SortBy(EngineColumn.Name);
        status.Engines.Slots.SortBy(EngineColumn.Name);
        status.Tick();
        Assert.Equal(status.Engines.Slots.Others.First(row => row.State == EngineState.Lost), Problem(NetworkProblemKind.Lost).Target);
    }

    [AvaloniaFact]
    public async Task Facts_WhenRedisDoesNotAnswer_ShowTheWaitAndNoNumber()
    {
        await StartInSyncAsync();
        await WriteEngineAsync(FirstPort, "DL-WALL-01");
        await UntilAsync(() => status.EnginesText == "1 running");

        for (var round = 1; round <= 2; round++)
        {
            memories[FirstPort].SimulateDisconnect("It was not possible to connect.");
            await UntilAsync(() => status.SyncText == "Reconnecting" && status.ResponseText == "No answer");
            SendEdits(38);
            TickFor(1);
            Assert.Equal("38", status.Traffic.SentText);
            TickFor(6);

            Assert.True(status.IsResponseMissing);
            Assert.False(status.CanResolveSync);
            Assert.Equal("Unknown", status.EnginesText);
            Assert.Equal(EngineState.Unknown, Assert.Single(status.Engines.Rows).State);
            Assert.Equal("38", status.Traffic.SentText);
            Assert.True(status.Traffic.IsSentWaiting);
            AssertNoProblem();

            memories[FirstPort].SimulateReconnect();
            await UntilAsync(() => status.SyncText == "In sync" && status.EnginesText == "1 running" && peer.PendingMessages == 0);
            TickFor(1);
            Assert.False(status.Traffic.IsSentWaiting);
            Assert.False(status.IsResponseMissing);
            AssertNoProblem();
        }
    }

    // A restart of Redis with no data, faster than the pause that the list sees by itself.
    [AvaloniaFact]
    public async Task Engines_AfterAShortOutage_HaveTimeToComeBack()
    {
        await StartInSyncAsync();
        await WriteEngineAsync(FirstPort, "DL-WALL-01");
        await UntilAsync(() => status.EnginesText == "1 running");

        for (var round = 1; round <= 2; round++)
        {
            memories[FirstPort].SimulateDisconnect();
            await UntilAsync(() => status.SyncText == "Reconnecting");
            Wait(Second);
            memories[FirstPort].SimulateReconnect();
            await RemoveEngineAsync(FirstPort, "DL-WALL-01");

            Assert.Equal(EngineState.Unknown, status.Engines.Rows[0].State);
            Assert.Equal("Unknown", status.EnginesText);
            AssertNoProblem();

            await WriteEngineAsync(FirstPort, "DL-WALL-01");
            await UntilAsync(() => status.EnginesText == "1 running");
        }
    }

    [AvaloniaFact]
    public async Task Sync_WhenTheProjectsDiffer_CanBeResolved()
    {
        await StartInSyncAsync();

        peer.IsJoined = false;

        Assert.Equal("Not in sync", status.SyncText);
        Assert.True(status.CanResolveSync);
    }

    [AvaloniaFact]
    public async Task Sync_WithOlderDataInRedis_CanBeResolvedAndIsNoSyncError()
    {
        await WriteSnapshotAsync(SyncProtocol.Version - 1);

        StartPeer();
        await UntilAsync(() => status.SyncText == "Older data in Redis");

        Assert.True(status.CanResolveSync);
        Assert.NotEmpty(peer.ErrorMessage);
        AssertNoProblem();
    }

    [AvaloniaFact]
    public async Task Sync_WhenAnUpdateIsNeeded_CannotBeResolved()
    {
        await WriteSnapshotAsync(SyncProtocol.Version + 1);

        StartPeer();
        await UntilAsync(() => status.SyncText == "Update needed");

        Assert.True(peer.IsConnected);
        Assert.False(status.CanResolveSync);
    }

    private async Task WriteSnapshotAsync(int protocol)
    {
        memories[FirstPort] = new InMemorySyncStore();
        await memories[FirstPort].ConnectAsync(CancellationToken.None);
        await memories[FirstPort].WriteSnapshotAsync(new Snapshot([1], new StreamPosition(1, 0), "other", DateTime.UtcNow, protocol));
    }

    [AvaloniaFact]
    public async Task Problems_WithASyncError_ShowItUntilItIsGone()
    {
        await StartInSyncAsync();

        for (var round = 1; round <= 2; round++)
        {
            peer.ErrorMessage = "The project is broken.";
            Assert.Equal(["Sync error"], ShownProblems());
            Assert.True(Problem(NetworkProblemKind.SyncError).IsDanger);
            Assert.Null(Problem(NetworkProblemKind.SyncError).Target);

            peer.ErrorMessage = string.Empty;
            AssertNoProblem();
        }
    }

    // A wrong address or password: the state alone says only Connecting.
    [AvaloniaFact]
    public void Problems_WithAnErrorBeforeTheFirstConnection_ShowTheSyncError()
    {
        StartPeer();

        peer.ErrorMessage = "It was not possible to connect.";

        Assert.Equal("Connecting", status.SyncText);
        Assert.Equal(["Sync error"], ShownProblems());
        Assert.Equal("No answer", status.ResponseText);
    }

    // The lines of the Log.

    [AvaloniaFact]
    public void Log_OfAnEngineThatIsLostAndBack_GetsOneLineForEach()
    {
        var expected = new List<string>();
        for (var round = 1; round <= 2; round++)
        {
            Read(PrimaryEngine("A"), Engine("B"));
            Read(PrimaryEngine("A"), Engine("B"));
            Assert.Equal(expected, Lines());

            Read(PrimaryEngine("A"));
            Read(PrimaryEngine("A"));
            Read(PrimaryEngine("A"));
            expected.Add("Warning: B is lost.");
            Assert.Equal(expected, Lines());

            Read(PrimaryEngine("A"), Engine("B"));
            Read(PrimaryEngine("A"), Engine("B"));
            expected.Add("Info: B is back.");
            Assert.Equal(expected, Lines());
        }
    }

    [AvaloniaFact]
    public void Log_OfAnEngineThatFreezes_GetsOneLine()
    {
        var expected = new List<string>();
        for (var round = 1; round <= 2; round++)
        {
            Read(PrimaryEngine("A"), Engine("B"));
            Read(PrimaryEngine("A"), FrozenEngine("B"));
            Read(PrimaryEngine("A"), FrozenEngine("B"));
            Read(PrimaryEngine("A"), FrozenEngine("B"));
            expected.Add("Warning: B is frozen.");
            Assert.Equal(expected, Lines());

            Read(PrimaryEngine("A"), Engine("B"));
            expected.Add("Info: B is back.");
        }
    }

    // A frozen engine that stays at zero is late as soon as it draws again.
    [AvaloniaTheory]
    [InlineData(EngineState.Running)]
    [InlineData(EngineState.Late)]
    [InlineData(EngineState.OtherVersion)]
    public void Log_OfAFrozenEngineThatDrawsAgain_SaysThatItIsBack(EngineState next)
    {
        var engine = next switch
        {
            EngineState.Running => AtTheEnd(Engine("B")),
            EngineState.OtherVersion => Engine("B") with { Protocol = SyncProtocol.Version + 1 },
            _ => Engine("B")
        };
        var expected = new List<string>();
        for (var round = 1; round <= 2; round++)
        {
            ReadLate(5, AtTheEnd(PrimaryEngine("A")), FrozenEngine("B"));
            Assert.Equal(EngineState.Frozen, StateOf("B"));
            expected.Add("Warning: B is frozen.");
            Assert.Equal(expected, Lines());

            ReadLate(2, AtTheEnd(PrimaryEngine("A")), engine);
            Assert.Equal(next, StateOf("B"));
            expected.Add("Info: B is back.");
            Assert.Equal(expected, Lines());
        }
    }

    [AvaloniaFact]
    public void Log_OfAFrozenEngineThatIsLost_GetsOneLineForTheLoss()
    {
        var expected = new List<string>();
        for (var round = 1; round <= 2; round++)
        {
            Read(PrimaryEngine("A"), FrozenEngine("B"));
            Read(PrimaryEngine("A"));
            Read(PrimaryEngine("A"));
            expected.AddRange(["Warning: B is frozen.", "Warning: B is lost."]);
            Assert.Equal(expected, Lines());

            Read(PrimaryEngine("A"), Engine("B"));
            expected.Add("Info: B is back.");
            Assert.Equal(expected, Lines());
        }
    }

    [AvaloniaFact]
    public void Log_OfALostEngineThatComesBackFrozen_SaysThatItIsFrozen()
    {
        Read(PrimaryEngine("A"), Engine("B"));
        var expected = new List<string>();
        for (var round = 1; round <= 2; round++)
        {
            Read(PrimaryEngine("A"));
            Read(PrimaryEngine("A"), FrozenEngine("B"));
            Read(PrimaryEngine("A"), FrozenEngine("B"));
            expected.AddRange(["Warning: B is lost.", "Warning: B is frozen."]);
            Assert.Equal(expected, Lines());
        }
    }

    [AvaloniaFact]
    public void Log_OfAFrozenEngineWithAnOutage_GetsNoLineForTheOutage()
    {
        var expected = new List<string>();
        for (var round = 1; round <= 2; round++)
        {
            Read(PrimaryEngine("A"), FrozenEngine("B"));
            expected.Add("Warning: B is frozen.");
            ReadOutageOfB();
            Read(PrimaryEngine("A"), FrozenEngine("B"));
            Assert.Equal(EngineState.Frozen, StateOf("B"));
            Assert.Equal(expected, Lines());

            ReadOutageOfB();
            Assert.Equal(expected, Lines());

            Read(PrimaryEngine("A"), Engine("B"));
            Read(PrimaryEngine("A"), Engine("B"));
            expected.Add("Info: B is back.");
            Assert.Equal(expected, Lines());
        }
    }

    private void ReadOutageOfB()
    {
        status.Engines.MarkConnectionLost();
        Read(PrimaryEngine("A"));
        Assert.Equal(EngineState.Unknown, StateOf("B"));
    }

    [AvaloniaFact]
    public void Log_OfTheEnginesOfOneReading_GetsOneLineForEachEngine()
    {
        var engines = Enumerable.Range(1, 43).Select(number => Engine($"DL-WALL-{number:00}")).ToArray();
        Read(engines);
        Read(engines);

        Read();
        Read();

        Assert.Equal(engines.Select(engine => $"Warning: {engine.Name} is lost."), Lines());
    }

    // Two engines with one name on one machine are two engines.
    [AvaloniaFact]
    public void Log_OfTwoEnginesWithOneName_TellsOnlyTheLostOne()
    {
        var first = Engine("A") with { PeerID = "first" };
        var second = Engine("A") with { PeerID = "second" };
        for (var reading = 0; reading < 6; reading++)
            Read(first, second);

        Read(first);
        Read(first);
        status.RemoveLostCommand.Execute(status.Engines.Rows.Single(row => row.State == EngineState.Lost));
        Read(first);
        Read(first);

        Assert.Equal(["Warning: A (PC-A) is lost."], Lines());
    }

    [AvaloniaFact]
    public void Log_OfALossWithAnOutageInIt_GetsNoSecondLine()
    {
        Read(PrimaryEngine("A"), Engine("B"));
        Read(PrimaryEngine("A"));

        for (var round = 1; round <= 2; round++)
        {
            status.Engines.MarkConnectionLost();
            Read(PrimaryEngine("A"));
            Assert.Equal(EngineState.Unknown, StateOf("B"));
            for (var reading = 0; reading < 12; reading++)
                Read(PrimaryEngine("A"));
            Assert.Equal(EngineState.Lost, StateOf("B"));
        }

        Assert.Equal(["Warning: B is lost."], Lines());

        status.Engines.MarkConnectionLost();
        Read(PrimaryEngine("A"));
        Read(PrimaryEngine("A"), Engine("B"));
        Read(PrimaryEngine("A"), Engine("B"));
        Assert.Equal(["Warning: B is lost.", "Info: B is back."], Lines());
    }

    [AvaloniaFact]
    public void Log_OfAnOutage_GetsALineOnlyForTheEngineThatStaysAway()
    {
        for (var round = 1; round <= 2; round++)
        {
            Read(PrimaryEngine("A"), Engine("B"), Engine("C" + round));
            status.Engines.MarkConnectionLost();
            TickFor(8);
            Read();
            Read(PrimaryEngine("A"));
            Read(PrimaryEngine("A"), Engine("B"));
            Assert.Equal(round - 1, Lines().Length);

            for (var reading = 0; reading < 10; reading++)
                Read(PrimaryEngine("A"), Engine("B"));
            Assert.Equal(Enumerable.Range(1, round).Select(number => $"Warning: C{number} is lost."), Lines());
        }
    }

    [AvaloniaFact]
    public void Log_OfAnEngineThatWasRemoved_SaysThatItIsBack()
    {
        for (var round = 1; round <= 2; round++)
        {
            Read(PrimaryEngine("A"), Engine("B"));
            Read(PrimaryEngine("A"));
            status.RemoveLostCommand.Execute(status.Engines.Rows.Single(row => row.Name == "B"));
            Read(PrimaryEngine("A"));
            Read(PrimaryEngine("A"));
            Assert.Equal(2 * round - 1, Lines().Length);

            // A restart gives the engine a new key.
            var restarted = Engine("B") with { PeerID = "restart " + round };
            Read(PrimaryEngine("A"), restarted);
            Read(PrimaryEngine("A"), restarted);
            Assert.Equal(2 * round, Lines().Length);
            Assert.Equal("Info: B is back.", Lines()[^1]);
        }
    }

    // The new key comes before the old one ends, or takes the line in the same reading.
    [AvaloniaFact]
    public void Log_OfARestartBeforeALoss_GetsNoLine()
    {
        for (var round = 1; round <= 2; round++)
        {
            var old = Engine("B") with { PeerID = "old " + round };
            var next = Engine("B") with { PeerID = "next " + round };
            Read(PrimaryEngine("A"), old);
            Read(PrimaryEngine("A"), old, next);
            Read(PrimaryEngine("A"), next);
            Read(PrimaryEngine("A"), next);
        }

        Assert.Empty(Lines());
    }

    [AvaloniaFact]
    public void Log_OfARestartAfterALoss_SaysThatItIsBack()
    {
        Read(PrimaryEngine("A"), Engine("B"));
        for (var round = 1; round <= 2; round++)
        {
            Read(PrimaryEngine("A"));
            Read(PrimaryEngine("A"));
            var restarted = Engine("B") with { PeerID = "restart " + round };
            Read(PrimaryEngine("A"), restarted);
            Read(PrimaryEngine("A"), restarted);
        }

        Assert.Equal(["Warning: B is lost.", "Info: B is back.", "Warning: B is lost.", "Info: B is back."], Lines());
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Log_OfAnotherRedis_ForgetsTheLosses(bool isRemoved)
    {
        for (var round = 1; round <= 2; round++)
        {
            Read(PrimaryEngine("A"), Engine("B"), Engine("C"));
            Read(PrimaryEngine("A"), Engine("C"));
            if (isRemoved)
                status.RemoveLostCommand.Execute(status.Engines.Rows.Single(row => row.Name == "B"));

            status.Engines.Clear();
            Read();
            Read(PrimaryEngine("A"), Engine("B"));
            Read(PrimaryEngine("A"), Engine("B"));

            Assert.Equal(Enumerable.Repeat("Warning: B is lost.", round), Lines());
        }
    }

    [AvaloniaFact]
    public async Task Log_OfThePeer_GetsTheLines()
    {
        await StartInSyncAsync();
        await WriteEngineAsync(FirstPort, "DL-WALL-23");
        await UntilAsync(() => status.EnginesText == "1 running");

        await RemoveEngineAsync(FirstPort, "DL-WALL-23");
        await WriteEngineAsync(FirstPort, "DL-WALL-23");
        await UntilAsync(() => status.EnginesText == "1 running");

        Assert.Equal(["Warning: DL-WALL-23 is lost.", "Info: DL-WALL-23 is back."], Lines());
    }

    // The start and the stop.

    [AvaloniaFact]
    public void Constructor_OfTheStatus_StartsNothing()
    {
        Assert.Equal(0, time.TimerCount);
        Assert.Equal("Not started", status.SyncText);
        Assert.Equal("Unknown", status.EnginesText);
        Assert.Equal(string.Empty, status.ResponseText);

        peer.ErrorMessage = "The project is broken.";

        AssertNoProblem();
        Assert.Empty(status.Traffic.SentValues);
    }

    [AvaloniaFact]
    public void Attach_TwoTimes_StartsOneTimerThatTicks()
    {
        status.Attach();
        status.Attach();
        Assert.Equal(1, time.TimerCount);

        time.FireDueTimers();
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(status.Traffic.SentValues);

        Wait(Second);
        time.FireDueTimers();
        Assert.Empty(status.Traffic.SentValues);
        Dispatcher.UIThread.RunJobs();
        Assert.Single(status.Traffic.SentValues);
    }

    [AvaloniaFact]
    public void Attach_TheTimer_RepeatsEachSecond()
    {
        var recorder = new PeriodRecorder();
        var recorded = new NetworkStatus(peer, provider.GetRequiredService<EngineMessages>(), recorder, provider.GetRequiredService<LanguageWatcher>(),
            provider.GetRequiredService<Preferences>(), provider.GetRequiredService<Log>());

        recorded.Attach();
        recorded.Detach();

        Assert.Equal([Second], recorder.Periods);
    }

    [AvaloniaFact]
    public async Task Detach_AnAttachedStatus_StopsTheTimerAndTheSubscriptions()
    {
        await StartInSyncAsync();
        Wait(Second);
        time.FireDueTimers();

        status.Detach();
        status.Detach();
        Assert.Equal(0, time.TimerCount);
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(status.Traffic.SentValues);

        var readings = 0;
        peer.PeersListed += (_, _) => readings++;
        await WriteEngineAsync(FirstPort, "DL-WALL-01");
        await UntilAsync(() => readings > 3);
        peer.ErrorMessage = "The project is broken.";
        provider.GetRequiredService<LanguageWatcher>().Attach();
        LanguageScope.ChangeTwoTimes(provider.GetRequiredService<InterfaceState>(),
            () => Assert.Equal("In sync", status.SyncText), () => { });

        Assert.Empty(status.Engines.Rows);
        AssertNoProblem();
    }

    [AvaloniaFact]
    public async Task Attach_AfterADetach_StartsAgainWithAnEmptyList()
    {
        await StartInSyncAsync();
        for (var round = 1; round <= 2; round++)
        {
            await WriteEngineAsync(FirstPort, "DL-WALL-01");
            await UntilAsync(() => status.Engines.Rows.Count == 1);
            TickFor(3);
            status.Detach();

            status.Attach();

            Assert.Empty(status.Engines.Rows);
            Assert.Empty(status.Traffic.SentValues);
            Assert.Equal(1, time.TimerCount);
        }
    }

    // Another Redis.

    [AvaloniaFact]
    public async Task Options_OfAnotherRedis_EmptyTheListBeforeTheNextTick()
    {
        await StartInSyncAsync();
        foreach (var port in new[] { OtherPort, FirstPort })
        {
            var old = "ENGINE-" + peer.Options.Port;
            await WriteEngineAsync(peer.Options.Port, old);
            await UntilAsync(() => status.Engines.Rows.Any(row => row.Name == old));
            SendEdits(5);
            await UntilAsync(() => peer.PendingMessages == 0);
            TickFor(1);
            memories[port] = new InMemorySyncStore();
            await memories[port].ConnectAsync(CancellationToken.None);
            await WriteEngineAsync(port, "ENGINE-" + port);

            peer.Stop();
            peer.Start(OptionsOf(port));

            Assert.Empty(status.Engines.Rows);
            Assert.Empty(status.Traffic.SentValues);
            Assert.Equal("10.0.0.5:" + port, status.RedisText);
            await UntilAsync(() => status.Engines.Rows.Count > 0);
            Assert.Equal(["ENGINE-" + port], status.Engines.Rows.Select(row => row.Name));

            // The old Redis is no outage of the new one, so a lost engine is lost at once.
            await RemoveEngineAsync(port, "ENGINE-" + port);
            Assert.Equal(EngineState.Lost, status.Engines.Rows[0].State);
            await UntilAsync(() => status.SyncText == "In sync");
            TickFor(1);
            // The project, with none of the old edits.
            Assert.Equal([1], status.Traffic.SentValues);
        }
    }

    [AvaloniaFact]
    public async Task Options_ThatAreTheSame_KeepTheEngines()
    {
        await StartInSyncAsync();
        await WriteEngineAsync(FirstPort, "DL-WALL-01");
        await UntilAsync(() => status.Engines.Rows.Count == 1);
        var row = status.Engines.Rows[0];
        var texts = new List<string>();
        status.PropertyChanged += (_, _) => texts.Add(status.SyncText);

        for (var round = 1; round <= 2; round++)
        {
            peer.Stop();
            await peer.Stopped;
            peer.Start(OptionsOf(FirstPort));
            Assert.Same(row, Assert.Single(status.Engines.Rows));
            await UntilAsync(() => texts.Contains("Connecting") && status.SyncText == "In sync");
            texts.Clear();
        }

        Assert.Same(row, Assert.Single(status.Engines.Rows));
    }

    [AvaloniaFact]
    public async Task Options_OfAnotherUserOfTheSameRedis_KeepTheLostEngine()
    {
        await StartInSyncAsync();
        await WriteEngineAsync(FirstPort, "DL-WALL-01");
        await UntilAsync(() => status.Engines.Rows.Count == 1);
        var row = status.Engines.Rows[0];
        await RemoveEngineAsync(FirstPort, "DL-WALL-01");
        Assert.Equal(EngineState.Lost, row.State);

        foreach (var name in new[] { "guest", "operator" })
        {
            peer.Stop();
            await peer.Stopped;
            peer.Start(OptionsOf(FirstPort) with { User = name, Password = name, PeerName = name });

            Assert.Same(row, Assert.Single(status.Engines.Rows));
            Assert.Equal(name, status.UserText);
            await UntilAsync(() => status.SyncText == "In sync");
            Assert.Same(row, Assert.Single(status.Engines.Rows));
        }
    }

    // Redis hangs with the connection open: the write of the key fails, and no reading comes.
    [AvaloniaFact]
    public async Task Facts_WhenRedisHangs_ShowNoAnswerThenUnknown()
    {
        await StartInSyncAsync();
        await WriteEngineAsync(FirstPort, "DL-WALL-01");
        await UntilAsync(() => status.EnginesText == "1 running");

        for (var round = 1; round <= 2; round++)
        {
            var readings = 0;
            EventHandler<PeersListedEventArgs> count = (_, _) => readings++;
            peer.PeersListed += count;
            stores[FirstPort].BeforeWritePeer = () => throw new TimeoutException("Redis hangs.");
            await UntilAsync(() => status.ResponseText == "No answer");
            await Task.Delay(100);
            readings = 0;

            TickFor(6);
            Assert.Equal("1 running", status.EnginesText);
            TickFor(1);
            Assert.Equal(0, readings);
            Assert.Equal("Unknown", status.EnginesText);
            Assert.Equal(EngineState.Unknown, status.Engines.Rows[0].State);
            Assert.Equal("In sync", status.SyncText);
            AssertNoProblem();

            peer.PeersListed -= count;
            stores[FirstPort].BeforeWritePeer = null;
            await UntilAsync(() => status.EnginesText == "1 running" && !status.IsResponseMissing);
        }
    }

    [AvaloniaFact]
    public async Task Sent_OfEdits_ShowsTheEditsOfTheLastSecond()
    {
        await StartInSyncAsync();
        TickFor(1);
        SendEdits(11);
        await UntilAsync(() => peer.PendingMessages == 0 && peer.SentMessages == 12);

        TickFor(1);
        Assert.Equal("11 / s", status.Traffic.SentText);

        TickFor(1);
        Assert.Equal("0 / s", status.Traffic.SentText);
        Assert.Equal([1, 11, 0], status.Traffic.SentValues);
    }

    // The messages from before the start of the status do not count.
    [AvaloniaFact]
    public async Task Received_OfEngineMessages_ShowsTheMessagesOfTheLastSecond()
    {
        var messages = provider.GetRequiredService<FakeLatestMessages>();
        messages.ReceivedMessages = 5000;
        await StartInSyncAsync();
        for (var round = 1; round <= 2; round++)
        {
            TickFor(1);
            Assert.Equal("0 / s", status.Traffic.ReceivedText);

            messages.ReceivedMessages += 240;
            TickFor(1);
            Assert.Equal("240 / s", status.Traffic.ReceivedText);
            Assert.Equal([0, 240], status.Traffic.ReceivedValues.TakeLast(2));
            Assert.All(status.Traffic.SentValues.Skip(1), value => Assert.Equal(0, value));
        }
    }

    [AvaloniaFact]
    public async Task Sent_WithEditsThatWait_SaysSoAfterTwoSeconds()
    {
        await StartInSyncAsync();
        TickFor(1);
        for (var round = 1; round <= 2; round++)
        {
            var gate = new TaskCompletionSource();
            stores[FirstPort].BeforeAppend = () => gate.Task;
            SendEdits(3);
            await UntilAsync(() => peer.PendingMessages == 3);
            TickFor(1);
            Assert.False(status.Traffic.IsSentWaiting);
            Assert.Equal("0 / s", status.Traffic.SentText);

            Wait(TimeSpan.FromMilliseconds(1));
            TickFor(1);
            Assert.True(status.Traffic.IsSentWaiting);
            Assert.Equal("3", status.Traffic.SentText);

            stores[FirstPort].BeforeAppend = null;
            gate.SetResult();
            await UntilAsync(() => peer.PendingMessages == 0);
            await Task.Delay(50);
            TickFor(1);
            Assert.False(status.Traffic.IsSentWaiting);
            TickFor(1);
        }
    }

    // Two short waits with no wait between them are not one long wait.
    [AvaloniaFact]
    public async Task Sent_WithTwoWaitsOfOneSecond_ShowsNoWait()
    {
        await StartInSyncAsync();
        for (var wait = 1; wait <= 3; wait++)
        {
            var gate = new TaskCompletionSource();
            stores[FirstPort].BeforeAppend = () => gate.Task;
            SendEdits(1);
            await UntilAsync(() => peer.PendingMessages == 1);
            TickFor(1);
            Assert.False(status.Traffic.IsSentWaiting);

            stores[FirstPort].BeforeAppend = null;
            gate.SetResult();
            await UntilAsync(() => peer.PendingMessages == 0);
            await Task.Delay(50);
        }
    }

    [AvaloniaFact]
    public void Texts_LanguageChangedTwoTimes_FollowAtOnce()
    {
        provider.GetRequiredService<LanguageWatcher>().Attach();
        status.Attach();
        Read(Engine("DL-WALL-01"), Engine("DL-WALL-23"));
        Read(Engine("DL-WALL-01"));
        string[] Texts() => [status.EnginesText, status.Traffic.SentText, .. ShownProblems()];

        LanguageScope.ChangeTwoTimes(provider.GetRequiredService<InterfaceState>(),
            () => Assert.Equal(["1 运行中", "0 条/秒", "1 个丢失: DL-WALL-23", "无主引擎"], Texts()),
            () => Assert.Equal(["1 running", "0 / s", "1 lost: DL-WALL-23", "No primary"], Texts()));
    }

    private sealed class PeriodRecorder : TimeProvider
    {
        public List<TimeSpan> Periods { get; } = [];

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            Periods.Add(period);
            return base.CreateTimer(callback, state, dueTime, period);
        }
    }
}
