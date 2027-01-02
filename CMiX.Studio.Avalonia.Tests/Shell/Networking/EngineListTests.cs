// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Specialized;
using System.ComponentModel;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Networking.Sync.Peers;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Shell.Networking;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Networking;

// The clock moves only when a test moves it. The times are the ones of the application.
public class EngineListTests
{
    private static readonly TimeSpan Interval = SyncTimings.Default.StoreCheckInterval;
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    private readonly FakeTimeProvider time = new();
    private readonly EngineList list;

    // Each change of a state, also one that lasts for a part of a reading.
    private readonly List<(string Name, EngineState State)> states = [];

    // The end of the stream at the next readings.
    private StreamPosition tail = At(1);

    public EngineListTests()
    {
        list = new EngineList(SyncTimings.Default, time);
        list.Rows.CollectionChanged += OnRowsChanged;
    }

    private void OnRowsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (EngineRow row in e.NewItems ?? Array.Empty<EngineRow>())
            row.PropertyChanged += OnRowChanged;
    }

    private void OnRowChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is EngineRow row && e.PropertyName == nameof(EngineRow.State))
            states.Add((row.Name, row.State));
    }

    private static StreamPosition At(long milliseconds) => new(milliseconds, 0);

    // An engine at the end of the stream, on a machine of its own.
    private static PeerInfo Engine(string id, string name) => new(id, name, "engine", "PC-" + name, At(1), SyncProtocol.Version)
    {
        Report = new EngineReport { FramesPerSecond = 60 }
    };

    private static PeerInfo PrimaryEngine(string id, string name) => Engine(id, name) with { Report = new EngineReport { IsPrimary = true } };

    private void Wait(TimeSpan span) => time.Now += (long)(span.TotalSeconds * time.TimestampFrequency);

    private void ReadNow(params PeerInfo[] peers) => list.AddReading(new PeersListedEventArgs(peers, tail));

    // The next reading at its time, with the ticks of the time between.
    private void Read(params PeerInfo[] peers)
    {
        Wait(Second);
        list.Tick();
        Wait(Interval - Second);
        ReadNow(peers);
        list.Tick();
    }

    // The ticks go on, and no reading comes.
    private void TickFor(TimeSpan span)
    {
        for (var passed = TimeSpan.Zero; passed < span; passed += Second)
        {
            Wait(Second);
            list.Tick();
        }
    }

    private EngineRow Row(string name) => Assert.Single(list.Rows, row => row.Name == name);

    private EngineState StateOf(string name) => Row(name).State;

    private void AssertNeverLost() => Assert.DoesNotContain(states, change => change.State == EngineState.Lost);

    [Fact]
    public void AddReading_WithStudiosAndEngines_ShowsOnlyTheEngines()
    {
        var studio = new PeerInfo("s", "Studio", "studio", "PC-S", At(1), SyncProtocol.Version);

        Read(studio, Engine("a", "A"), Engine("b", "B"));

        Assert.Equal(["A", "B"], list.Rows.Select(row => row.Name));
        Assert.All(list.Rows, row => Assert.Equal(EngineState.Running, row.State));
        Assert.Equal("PC-A", Row("A").Host);
    }

    // The patch of the engine writes its role with a capital letter.
    [Fact]
    public void AddReading_OfAnEngineWithACapitalInItsRole_ShowsTheEngine()
    {
        var engine = Engine("a", "A") with { Role = "Engine" };

        Read(engine);
        Read(engine);

        Assert.Equal(EngineState.Running, Assert.Single(list.Rows).State);
        Assert.Equal(1, list.RunningCount);
    }

    [Fact]
    public void AddReading_WithTheSameEngineTwoTimes_ShowsOneLine()
    {
        Read(Engine("a", "A"), Engine("a", "A"));
        Read(Engine("a", "A"), Engine("a", "A"));

        Assert.Single(list.Rows);
        Assert.False(Row("A").IsNameShared);
    }

    [Fact]
    public void AddReading_OfTheSameEngines_KeepsTheLines()
    {
        Read(Engine("a", "A"), Engine("b", "B"));
        var rows = list.Rows.ToArray();
        var changes = 0;
        list.Rows.CollectionChanged += (_, _) => changes++;

        Read(Engine("b", "B"), Engine("a", "A"));
        Read(Engine("a", "A") with { Report = new EngineReport { FramesPerSecond = 30 } }, Engine("b", "B"));

        Assert.Equal(rows, list.Rows);
        Assert.Equal(0, changes);
        Assert.Equal(30, Row("A").Report?.FramesPerSecond);
    }

    // The view gets a line with its name and its state.
    [Fact]
    public void Rows_WhenALineComes_HoldTheWholeLine()
    {
        var added = new List<(string Name, EngineState State)>();
        list.Rows.CollectionChanged += (_, e) => added.AddRange(e.NewItems!.Cast<EngineRow>().Select(row => (row.Name, row.State)));

        Read(Engine("a", "A"));

        Assert.Equal(("A", EngineState.Running), Assert.Single(added));
    }

    [Fact]
    public void Report_OfAnEngineWithNoNumbers_IsNull()
    {
        Read(Engine("a", "A") with { Report = null }, Engine("b", "B") with { Report = new EngineReport { CpuPercent = 5 } });

        Assert.Null(Row("A").Report);
        Assert.Equal(EngineState.Running, StateOf("A"));
        Assert.Equal(5, Row("B").Report?.CpuPercent);
        Assert.NotNull(Row("B").Report);
        Assert.Null(Row("B").Report?.GpuPercent);
    }

    [Fact]
    public void AddReading_WithoutACrashedEngine_ShowsItLostUntilItIsBack()
    {
        Read(Engine("a", "A"), Engine("b", "B"));
        var lost = Row("A");

        for (var round = 1; round <= 2; round++)
        {
            Read(Engine("b", "B"));
            Assert.Equal(EngineState.Lost, lost.State);
            Assert.Equal(Interval, lost.LostFor);
            Assert.Null(lost.Report);
            Wait(Second);
            list.Tick();
            Assert.Equal(Interval + Second, lost.LostFor);
            Read(Engine("b", "B"));
            Assert.Equal(EngineState.Lost, lost.State);
            Assert.Equal(EngineState.Running, StateOf("B"));

            Read(Engine("a", "A"), Engine("b", "B"));
            Assert.Same(lost, Row("A"));
            Assert.Equal(EngineState.Running, lost.State);
            Assert.Equal(TimeSpan.Zero, lost.LostFor);
        }

        Assert.Equal(2, states.Count(change => change == ("A", EngineState.Lost)));
    }

    [Fact]
    public void RemoveLost_OfALostEngine_TakesTheLineOutUntilItIsBack()
    {
        Read(Engine("a", "A"), Engine("b", "B"));
        var first = Row("A");
        list.RemoveLost(first);
        Assert.Contains(first, list.Rows);

        Read(Engine("b", "B"));
        list.RemoveLost(first);
        Assert.Equal("B", Assert.Single(list.Rows).Name);
        Read(Engine("b", "B"));
        Assert.Single(list.Rows);

        Read(Engine("a", "A"), Engine("b", "B"));
        Assert.Equal(EngineState.Running, StateOf("A"));
        Assert.Same(first, Row("A"));
    }

    // The engine is a new peer after a restart.
    [Fact]
    public void AddReading_WithTwoRestartsOfALostEngine_KeepsTheLine()
    {
        Read(Engine("a1", "A"));
        var row = Row("A");

        foreach (var id in new[] { "a2", "a3" })
        {
            Read();
            Read();
            Assert.Equal(EngineState.Lost, row.State);

            Read(Engine(id, "A"));
            Read(Engine(id, "A"));
            Assert.Same(row, Assert.Single(list.Rows));
            Assert.Equal(EngineState.Running, row.State);
        }
    }

    // The old keys live for some seconds more. The second restart comes before the first old key ends.
    [Fact]
    public void AddReading_WithTwoRestartsFasterThanTheKeyEnds_ShowsNoLostEngine()
    {
        Read(PrimaryEngine("a1", "A"));
        Read(PrimaryEngine("a1", "A"), PrimaryEngine("a2", "A"));
        Assert.Equal(2, list.Rows.Count);
        Assert.Equal(1, list.PrimaryCount);
        Read(PrimaryEngine("a1", "A"), PrimaryEngine("a2", "A"), PrimaryEngine("a3", "A"));
        Assert.Equal(3, list.Rows.Count);
        Assert.Equal(1, list.PrimaryCount);

        Read(PrimaryEngine("a2", "A"), PrimaryEngine("a3", "A"));
        Assert.Equal(2, list.Rows.Count);
        Read(PrimaryEngine("a3", "A"));
        Read(PrimaryEngine("a3", "A"));

        Assert.Equal(EngineState.Running, Assert.Single(list.Rows).State);
        Assert.Same(list.Rows[0], list.Primary);
        AssertNeverLost();
    }

    // Two engines that run together for a long time are no restart.
    [Fact]
    public void AddReading_WithoutOneOfTwoEnginesOfOneMachine_ShowsItLost()
    {
        Read(PrimaryEngine("a1", "A"));
        for (var number = 0; number < 10; number++)
            Read(PrimaryEngine("a1", "A"), PrimaryEngine("a2", "A"));
        Assert.Equal(2, list.PrimaryCount);

        Read(PrimaryEngine("a2", "A"));
        Read(PrimaryEngine("a2", "A"));

        Assert.Equal([EngineState.Lost, EngineState.Running], list.Rows.Select(row => row.State));
    }

    [Fact]
    public void AddReading_WithOneNameOnTwoMachines_KeepsTwoLines()
    {
        var first = Engine("a", "A") with { Host = "PC-1" };
        var second = Engine("b", "A") with { Host = "PC-2" };
        Read(first, Engine("c", "C"));
        Assert.All(list.Rows, row => Assert.False(row.IsNameShared));

        for (var round = 1; round <= 2; round++)
        {
            // The second machine must not take the line of the first.
            Read(second, Engine("c", "C"));
            Read(second, Engine("c", "C"));
            Assert.Equal([EngineState.Lost, EngineState.Running], RowsOfA().Select(row => row.State));
            Assert.All(RowsOfA(), row => Assert.True(row.IsNameShared));
            Assert.False(Row("C").IsNameShared);

            Read(first, second, Engine("c", "C"));
            Assert.Equal(["PC-1", "PC-2"], RowsOfA().Select(row => row.Host));
        }

        Read(second, Engine("c", "C"));
        list.RemoveLost(RowsOfA()[0]);
        Assert.False(Row("A").IsNameShared);
    }

    private EngineRow[] RowsOfA() => list.Rows.Where(row => row.Name == "A").ToArray();

    [Fact]
    public void State_OfAnEngineThatStopsToFollow_IsLateAfterTwoReadingsAboveTheLimit()
    {
        Read(Engine("a", "A"), Engine("b", "B"));

        // The first tail above the engine comes at reading 1, so readings 4 and 5 are above the limit.
        for (var number = 1; number <= 7; number++)
        {
            tail = At(1 + number);
            Read(Engine("a", "A"), Engine("b", "B") with { LastAppliedId = tail });
            Assert.Equal((number - 1) * Interval, Row("A").Age);
            Assert.Equal(number >= 5 ? EngineState.Late : EngineState.Running, StateOf("A"));
            Assert.Equal(EngineState.Running, StateOf("B"));
        }

        Read(Engine("a", "A") with { LastAppliedId = tail }, Engine("b", "B") with { LastAppliedId = tail });
        Assert.Equal(EngineState.Running, StateOf("A"));
        Assert.Equal(TimeSpan.Zero, Row("A").Age);
    }

    private static EngineReport Frames(double? framesPerSecond, double? slowestFrame) =>
        new() { FramesPerSecond = framesPerSecond, SlowestFrame = slowestFrame };

    [Fact]
    public void State_OfAnEngineWithNoFramesForFiveSeconds_IsFrozenUntilAFrameComes()
    {
        for (var round = 1; round <= 2; round++)
        {
            Read(Engine("a", "A") with { Report = Frames(0, 4999) });
            Assert.Equal(EngineState.Running, StateOf("A"));
            Read(Engine("a", "A") with { Report = Frames(0, 5000) });
            Assert.Equal(EngineState.Frozen, StateOf("A"));
            Read(Engine("a", "A") with { Report = Frames(0, 7000) });
            Assert.Equal(EngineState.Frozen, StateOf("A"));
            Assert.Equal(1, list.RunningCount);

            // The frame that ended the hang is long, and the engine draws again.
            Read(Engine("a", "A") with { Report = Frames(30, 8000) });
            Assert.Equal(EngineState.Running, StateOf("A"));
        }
    }

    // CMiX.Console has no main loop, so it gives no frames.
    [Fact]
    public void State_OfAnEngineThatGivesNoFrames_IsRunning()
    {
        Read(Engine("a", "A") with { Report = Frames(null, null) }, Engine("b", "B") with { Report = null });
        Read(Engine("a", "A") with { Report = Frames(null, null) }, Engine("b", "B") with { Report = null });

        Assert.All(list.Rows, row => Assert.Equal(EngineState.Running, row.State));
    }

    [Fact]
    public void State_OfAFrozenEngineThatIsLateToo_IsFrozenThenLate()
    {
        var frozen = Engine("a", "A") with { Report = Frames(0, 20000) };
        Read(frozen);
        tail = At(9);
        for (var number = 0; number < 6; number++)
        {
            Read(frozen);
            Assert.Equal(EngineState.Frozen, StateOf("A"));
        }

        Read(Engine("a", "A"));
        Assert.Equal(EngineState.Late, StateOf("A"));
        Read(Engine("a", "A") with { LastAppliedId = tail });
        Assert.Equal(EngineState.Running, StateOf("A"));
    }

    [Fact]
    public void State_OfAFrozenEngineOfAnotherVersionOrLost_IsTheOtherState()
    {
        var frozen = Engine("a", "A") with { Report = Frames(0, 20000) };
        Read(frozen with { Protocol = SyncProtocol.Version + 1 });
        Assert.Equal(EngineState.OtherVersion, StateOf("A"));

        Read(frozen);
        Assert.Equal(EngineState.Frozen, StateOf("A"));
        Read();
        Assert.Equal(EngineState.Lost, StateOf("A"));
    }

    // The engine loads the project again, so it says zero for some readings. The tail is one hour old.
    [Fact]
    public void State_OfAPositionThatGoesDown_CountsFromThatReading()
    {
        Read(Engine("a", "A"));
        for (var number = 0; number < 100; number++)
            Read(Engine("a", "A"));

        for (var round = 1; round <= 2; round++)
        {
            Read(Engine("a", "A") with { LastAppliedId = StreamPosition.Zero });
            Assert.Equal(TimeSpan.Zero, Row("A").Age);
            Read(Engine("a", "A") with { LastAppliedId = StreamPosition.Zero });
            Assert.Equal(Interval, Row("A").Age);
            Assert.Equal(EngineState.Running, StateOf("A"));
            Read(Engine("a", "A"));
        }
    }

    // Two old readings with a missing one between them are not two in a row.
    [Fact]
    public void State_OfALateEngineThatWasMissing_NeedsTwoReadingsAgain()
    {
        Read(Engine("a", "A"));
        tail = At(9);
        for (var number = 0; number < 5; number++)
            Read(Engine("a", "A"));
        Assert.Equal(EngineState.Late, StateOf("A"));

        Read();
        Assert.Equal(TimeSpan.Zero, Row("A").Age);
        Read(Engine("a", "A"));
        Assert.Equal(EngineState.Running, StateOf("A"));
        Read(Engine("a", "A"));
        Assert.Equal(EngineState.Late, StateOf("A"));
    }

    // The position of the engine never moves, and the engine is never late.
    [Fact]
    public void State_OfAnEngineWithAnotherProtocol_IsOtherVersion()
    {
        var other = Engine("a", "A") with { Protocol = SyncProtocol.Version + 1, LastAppliedId = StreamPosition.Zero };

        for (var number = 1; number <= 10; number++)
        {
            tail = At(1 + number);
            Read(other, Engine("b", "B") with { LastAppliedId = tail });
            Assert.Equal(EngineState.OtherVersion, StateOf("A"));
            Assert.Equal(TimeSpan.Zero, Row("A").Age);
        }

        Read(Engine("a2", "A") with { LastAppliedId = tail }, Engine("b", "B") with { LastAppliedId = tail });
        Read(Engine("a2", "A") with { LastAppliedId = tail }, Engine("b", "B") with { LastAppliedId = tail });
        Assert.Equal(EngineState.Running, StateOf("A"));
    }

    // Engine C was away while the tail moved. Its age counts from the oldest tail that is left.
    [Fact]
    public void AddReading_WithAnEngineOfAnotherVersion_ForgetsTheOldTails()
    {
        var other = Engine("a", "A") with { Protocol = SyncProtocol.Version + 1, LastAppliedId = StreamPosition.Zero };
        Read(other, Engine("b", "B"), Engine("c", "C"));

        for (var number = 1; number <= 10; number++)
        {
            tail = At(1 + number);
            Read(other, Engine("b", "B") with { LastAppliedId = tail });
        }

        Read(other, Engine("b", "B") with { LastAppliedId = tail }, Engine("c", "C"));
        Assert.Equal(Interval, Row("C").Age);
    }

    [Fact]
    public void State_OfALateEngineAfterAnOutage_NeedsTwoReadingsAgain()
    {
        Read(Engine("a", "A"));
        tail = At(9);
        for (var number = 0; number < 5; number++)
            Read(Engine("a", "A"));

        for (var round = 1; round <= 2; round++)
        {
            Assert.Equal(EngineState.Late, StateOf("A"));
            list.MarkConnectionLost();
            Read(Engine("a", "A"));
            Assert.Equal(EngineState.Running, StateOf("A"));
            Read(Engine("a", "A"));
        }

        Assert.Equal(EngineState.Late, StateOf("A"));
    }

    [Fact]
    public void Grace_OfTheApplication_IsTheSumOfTheNamedTimes()
    {
        var timings = SyncTimings.Default;
        var write = timings.StoreCheckInterval + RedisSyncStore.CommandTimeout;

        Assert.Equal(RedisSyncStore.ReconnectTime + write + timings.StoreCheckInterval, EngineGrace.LengthOf(SyncTimings.Default));
        Assert.Equal(TimeSpan.FromSeconds(20), EngineGrace.LengthOf(SyncTimings.Default));
    }

    // The state changes only after the last reading is older than 6 s.
    [Fact]
    public void Tick_WithNoReadingForSixSeconds_ShowsEveryEngineAsUnknown()
    {
        Read(Engine("a", "A"), Engine("b", "B"));
        Read(Engine("b", "B"));

        for (var round = 1; round <= 2; round++)
        {
            var before = list.Rows.Select(row => row.State).ToArray();
            TickFor(SyncTimings.Default.PeerTimeToLive);
            Assert.Equal(before, list.Rows.Select(row => row.State));
            TickFor(20 * Second);
            Assert.All(list.Rows, row => Assert.Equal(EngineState.Unknown, row.State));

            ReadNow(Engine("a", "A"), Engine("b", "B"));
            Read(Engine("a", "A"), Engine("b", "B"));
            Assert.All(list.Rows, row => Assert.Equal(EngineState.Running, row.State));
        }
    }

    // Redis stops, and the Studio sees the lost connection. The outage is longer than the grace.
    [Fact]
    public void AddReading_AfterALongOutage_ShowsNoLostEngine()
    {
        Read(Engine("a", "A"), Engine("b", "B"));

        for (var round = 1; round <= 2; round++)
        {
            list.MarkConnectionLost();
            TickFor(60 * Second);
            Assert.All(list.Rows, row => Assert.Equal(EngineState.Unknown, row.State));

            ReadNow();
            Read(Engine("b", "B"));
            Assert.Equal(EngineState.Unknown, StateOf("A"));
            Assert.Equal(60, Row("B").Report?.FramesPerSecond);
            Read(Engine("a", "A"), Engine("b", "B"));
            Read(Engine("a", "A"), Engine("b", "B"));
            Assert.All(list.Rows, row => Assert.Equal(EngineState.Running, row.State));
        }

        AssertNeverLost();
    }

    // All the keys are gone, and the 43 engines come back one by one during the whole grace.
    [Fact]
    public void AddReading_AfterAShortRestartOfRedis_ShowsNoLostEngine()
    {
        var engines = Enumerable.Range(1, 43).Select(number => Engine($"id-{number}", $"DL-WALL-{number:00}")).ToArray();
        Read(engines);
        Read(engines);
        var rows = list.Rows.ToArray();

        for (var round = 1; round <= 2; round++)
        {
            list.MarkConnectionLost();
            for (var number = 0; number < 10; number++)
            {
                var back = engines.Length * number / 9;
                Read(engines[..back]);
                Assert.Equal(back, list.Rows.Count(row => row.State == EngineState.Running));
                Assert.Equal(engines.Length - back, list.Rows.Count(row => row.State == EngineState.Unknown));
            }

            for (var number = 0; number < 10; number++)
                Read(engines);
        }

        AssertNeverLost();
        Assert.Equal(rows, list.Rows);
    }

    [Fact]
    public void AddReading_WithoutAnEngineThatDiedInAnOutage_ShowsItLostAfterTheGrace()
    {
        Read(Engine("a", "A"), Engine("b", "B"));
        list.MarkConnectionLost();
        Read(Engine("b", "B"));
        var readings = (int)(EngineGrace.LengthOf(SyncTimings.Default) / Interval);

        for (var number = 1; number < readings; number++)
        {
            Read(Engine("b", "B"));
            Assert.Equal(EngineState.Unknown, StateOf("A"));
        }

        Read(Engine("b", "B"));
        Assert.Equal(EngineState.Lost, StateOf("A"));
        Assert.Equal(EngineGrace.LengthOf(SyncTimings.Default) + Interval, Row("A").LostFor);
        Read(Engine("b", "B"));
        Assert.Equal(EngineState.Lost, StateOf("A"));
        Assert.Equal(1, states.Count(change => change == ("A", EngineState.Lost)));
    }

    // The next reading comes before the first end of the grace, or the ticks go past it.
    [Theory]
    [InlineData(5)]
    [InlineData(9)]
    public void MarkConnectionLost_TwoTimesInOneGrace_StartsTheGraceAgain(int readings)
    {
        Read(Engine("a", "A"));
        list.MarkConnectionLost();
        for (var number = 0; number < readings; number++)
            Read();
        Assert.Equal(EngineState.Unknown, StateOf("A"));

        list.MarkConnectionLost();
        list.MarkConnectionLost();
        TickFor(5 * Second);
        ReadNow();
        for (var number = 1; number < (int)(EngineGrace.LengthOf(SyncTimings.Default) / Interval); number++)
        {
            Read();
            Assert.Equal(EngineState.Unknown, StateOf("A"));
        }

        Read(Engine("a", "A"));
        Assert.Equal(EngineState.Running, StateOf("A"));
        AssertNeverLost();
    }

    // The engine restarts while Redis is away, so its peer is new and its old key is gone.
    [Fact]
    public void AddReading_WithARestartDuringAnOutage_KeepsTheLine()
    {
        Read(Engine("a1", "A"));
        var row = Row("A");

        foreach (var id in new[] { "a2", "a3" })
        {
            list.MarkConnectionLost();
            Read();
            Read(Engine(id, "A"));
            Read(Engine(id, "A"));
            Assert.Same(row, Assert.Single(list.Rows));
        }

        AssertNeverLost();
    }

    // The timer stops with the computer, so no tick and no lost connection comes. Then the first reading finds no key.
    [Fact]
    public void AddReading_AfterTheComputerSlept_ShowsNoLostEngine()
    {
        Read(Engine("a", "A"), Engine("b", "B"));

        for (var round = 1; round <= 2; round++)
        {
            Wait(TimeSpan.FromHours(1));
            ReadNow();
            Assert.All(list.Rows, row => Assert.Equal(EngineState.Unknown, row.State));
            Read();
            Read(Engine("a", "A"), Engine("b", "B"));
            Read(Engine("a", "A"), Engine("b", "B"));
            Assert.All(list.Rows, row => Assert.Equal(EngineState.Running, row.State));
        }

        AssertNeverLost();
    }

    // 4 s is the time to live less the interval.
    [Fact]
    public void AddReading_AfterAPauseOfFourSeconds_StillShowsALostEngine()
    {
        Read(Engine("a", "A"));

        Wait(2 * Interval);
        ReadNow();
        Assert.Equal(EngineState.Lost, StateOf("A"));

        Wait(2 * Interval + TimeSpan.FromMilliseconds(100));
        ReadNow();
        Assert.Equal(EngineState.Unknown, StateOf("A"));
    }

    // The stream starts again below the engines, and then below zero of the old one.
    [Fact]
    public void AddReading_WithAStreamThatStartsAgain_ShowsNoLateEngine()
    {
        tail = At(1000);
        Read(Engine("a", "A") with { LastAppliedId = tail });
        for (var number = 0; number < 10; number++)
            Read(Engine("a", "A") with { LastAppliedId = tail });

        foreach (var start in new[] { 100, 10 })
        {
            tail = At(start);
            Read(Engine("a", "A") with { LastAppliedId = At(1000) });
            Read(Engine("a", "A") with { LastAppliedId = StreamPosition.Zero });
            Read(Engine("a", "A") with { LastAppliedId = StreamPosition.Zero });
            Read(Engine("a", "A") with { LastAppliedId = tail });
        }

        Assert.DoesNotContain(states, change => change.State == EngineState.Late);
    }

    [Fact]
    public void Clear_ForAnotherRedis_ForgetsTheEnginesAndTheStream()
    {
        for (var round = 1; round <= 2; round++)
        {
            tail = At(1);
            Read(PrimaryEngine("a", "A"));
            Read();

            list.Clear();
            Assert.Empty(list.Rows);
            Assert.Null(list.Primary);
            Assert.Equal(0, list.PrimaryCount);
            TickFor(10 * Second);

            tail = At(2);
            Read(Engine("b", "B"));
            Read(Engine("b", "B"));
            Assert.Equal("B", Assert.Single(list.Rows).Name);
            Assert.Equal(Interval, Row("B").Age);
            list.Clear();
        }
    }

    [Fact]
    public void Primary_OfTwoEngines_IsTheFirstByName()
    {
        Read(Engine("c", "C"));
        Assert.Null(list.Primary);
        Assert.Equal(0, list.PrimaryCount);

        Read(Engine("c", "C"), PrimaryEngine("b", "B"), PrimaryEngine("a", "A"));
        Assert.Same(Row("A"), list.Primary);
        Assert.Equal(2, list.PrimaryCount);

        // The role can change while the engine runs.
        Read(Engine("c", "C"), PrimaryEngine("b", "B"), Engine("a", "A"));
        Assert.Same(Row("B"), list.Primary);
        Assert.Equal(1, list.PrimaryCount);

        Read(Engine("c", "C"), Engine("b", "B"), Engine("a", "A"));
        Assert.Null(list.Primary);
        Assert.Equal(0, list.PrimaryCount);
    }

    [Fact]
    public void Primary_ThatIsLost_StaysUntilAnotherEngineSaysPrimary()
    {
        Read(PrimaryEngine("a", "A"), Engine("b", "B"));
        var lost = Row("A");
        Read(Engine("b", "B"));
        Read(Engine("b", "B"));
        Assert.Same(lost, list.Primary);
        Assert.Equal(EngineState.Lost, lost.State);
        Assert.Equal(1, list.PrimaryCount);

        Read(PrimaryEngine("b", "B"));
        Assert.Same(Row("B"), list.Primary);
        Assert.Equal(1, list.PrimaryCount);

        Read(PrimaryEngine("a", "A"), PrimaryEngine("b", "B"));
        Assert.Same(lost, list.Primary);
        Assert.Equal(2, list.PrimaryCount);
    }

    [Fact]
    public void Primary_ThatIsLostAndRemoved_IsNull()
    {
        for (var round = 1; round <= 2; round++)
        {
            Read(PrimaryEngine("a", "A"), Engine("b", "B"));
            Read(Engine("b", "B"));
            list.RemoveLost(Row("A"));
            Assert.Null(list.Primary);
            Assert.Equal(0, list.PrimaryCount);

            Read(Engine("b", "B"));
            Assert.Null(list.Primary);
        }
    }

    [Fact]
    public void Primary_DuringAnOutage_Stays()
    {
        Read(PrimaryEngine("a", "A"), Engine("b", "B"));
        list.MarkConnectionLost();
        TickFor(10 * Second);
        Assert.Same(Row("A"), list.Primary);

        ReadNow(Engine("b", "B"));
        Read(Engine("b", "B"));
        Assert.Same(Row("A"), list.Primary);
        Assert.Equal(EngineState.Unknown, StateOf("A"));
        Assert.Equal(1, list.PrimaryCount);
    }

    [Fact]
    public void RunningCount_OfEachState_CountsTheEnginesOfTheLastReading()
    {
        Assert.Null(list.RunningCount);

        Read(Engine("a", "A"), Engine("b", "B"), Engine("c", "C") with { Protocol = SyncProtocol.Version + 1 });
        Assert.Equal(3, list.RunningCount);

        Read(Engine("a", "A"));
        Assert.Equal(1, list.RunningCount);

        Read();
        Assert.Equal(0, list.RunningCount);

        list.Clear();
        Assert.Null(list.RunningCount);
    }

    [Fact]
    public void RunningCount_DuringAnOutage_IsNullUntilAnEngineIsBack()
    {
        for (var round = 1; round <= 2; round++)
        {
            Read(Engine("a", "A"), Engine("b", "B"));
            list.MarkConnectionLost();
            TickFor(6 * Second);
            Assert.Equal(2, list.RunningCount);
            TickFor(Second);
            Assert.Null(list.RunningCount);

            ReadNow();
            Assert.Null(list.RunningCount);
            Read(Engine("a", "A"));
            Assert.Equal(1, list.RunningCount);
        }
    }

    [Fact]
    public void MarkConnectionLost_BeforeTheFirstReading_GivesNoGrace()
    {
        for (var round = 1; round <= 2; round++)
        {
            list.Clear();
            list.MarkConnectionLost();
            Read(Engine("a", "A"));
            Read();
            Assert.Equal(EngineState.Lost, StateOf("A"));
        }
    }

    [Fact]
    public void ShownName_OfTwoEnginesWithOneName_HoldsTheMachine()
    {
        Read(Engine("a", "A"), Engine("b", "B"));
        var row = Row("A");
        var changes = 0;
        row.PropertyChanged += (_, e) => changes += e.PropertyName == nameof(EngineRow.ShownName) ? 1 : 0;
        Assert.Equal("A", row.ShownName);

        Read(Engine("a", "A"), Engine("b", "B"), Engine("c", "A") with { Host = "PC-12" });
        Assert.Equal("A (PC-A)", row.ShownName);
        Assert.Equal(1, changes);

        Read(Engine("a", "A") with { Host = "PC-13" }, Engine("b", "B"), Engine("c", "A") with { Host = "PC-12" });
        Assert.Equal("A (PC-13)", row.ShownName);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void RemoveLost_OfAnEngineThatRestarts_GivesItsLineBack()
    {
        Read(Engine("a", "A"), Engine("b", "B"));
        var row = Row("B");
        for (var round = 1; round <= 2; round++)
        {
            Read(Engine("a", "A"));
            list.RemoveLost(row);
            Read(Engine("a", "A"));
            Assert.DoesNotContain(row, list.Rows);

            Read(Engine("a", "A"), Engine("restart " + round, "B"));
            Read(Engine("a", "A"), Engine("restart " + round, "B"));
            Assert.Same(row, Row("B"));
            Assert.Contains(row, list.Slots.Others);
            Assert.Equal(EngineState.Running, row.State);
        }
    }

    // Two engines with one name on one machine are two engines.
    [Fact]
    public void RemoveLost_OfAnEngineThatComesBackWithASecondOne_GivesTheLineToOneOfThem()
    {
        Read(Engine("b", "B"));
        var row = Row("B");
        Read();
        list.RemoveLost(row);

        Read(Engine("b", "B"));
        Read(Engine("b", "B"), Engine("second", "B"));
        Read(Engine("b", "B"), Engine("second", "B"));

        Assert.Equal(2, list.Rows.Distinct().Count());
        Assert.Same(row, list.Rows[0]);
    }

    [Fact]
    public void RemoveLost_OfTooManyEngines_ForgetsTheFirst()
    {
        var engines = Enumerable.Range(0, EngineRestarts.MaxRemoved + 1).Select(number => Engine("id " + number, "E" + number)).ToArray();
        Read(engines);
        var rows = list.Rows.ToArray();
        Read();
        foreach (var row in rows)
            list.RemoveLost(row);

        Read(engines);
        Read(engines);

        Assert.NotSame(rows[0], Row("E0"));
        Assert.Same(rows[1], Row("E1"));
        Assert.Same(rows[^1], Row(engines[^1].Name));
    }
}
