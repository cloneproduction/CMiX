// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Specialized;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Store;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.UI.Controls.Buttons;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Networking;

// The order of the engines without the primary. An engine is named by one letter.
public class EngineListOrderTests
{
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    private readonly FakeTimeProvider time = new();
    private readonly EngineList list;

    // The changes of the lines on the screen. A line that gets another engine is no change.
    private readonly List<NotifyCollectionChangedAction> changes = [];

    public EngineListOrderTests()
    {
        list = new EngineList(SyncTimings.Default, time);
        list.Slots.CollectionChanged += (_, e) => changes.Add(e.Action);
    }

    private static PeerInfo Engine(string name, EngineReport? report) =>
        new("id-" + name, name, "engine", "PC-" + name, new StreamPosition(1, 0), SyncProtocol.Version) { Report = report };

    private static PeerInfo Gpu(string name, double? percent) => Engine(name, new EngineReport { GpuPercent = percent });

    private static PeerInfo Primary(string name) => Engine(name, new EngineReport { IsPrimary = true });

    private static EngineReport ReportWith(EngineColumn column, double? number) => column switch
    {
        EngineColumn.GpuPercent => new EngineReport { GpuPercent = number },
        EngineColumn.VramUsed => new EngineReport { VramUsed = (long?)number },
        EngineColumn.CpuPercent => new EngineReport { CpuPercent = number },
        EngineColumn.SlowestFrame => new EngineReport { SlowestFrame = number },
        EngineColumn.FramesPerSecond => new EngineReport { FramesPerSecond = number },
        _ => throw new ArgumentOutOfRangeException(nameof(column)),
    };

    private void Read(params PeerInfo[] peers)
    {
        TickFor(2 * Second);
        list.AddReading(new PeersListedEventArgs(peers, new StreamPosition(1, 0)));
    }

    private void TickFor(TimeSpan span)
    {
        for (var passed = TimeSpan.Zero; passed < span; passed += Second)
        {
            time.Now += time.TimestampFrequency;
            list.Tick();
        }
    }

    private string Names()
    {
        Assert.Equal(list.Others, list.Slots.Select(slot => slot.Engine));
        return string.Concat(list.Others.Select(row => row.Name));
    }

    [Fact]
    public void Others_AtTheStart_AreInTheOrderOfTheNames()
    {
        Read(Gpu("C", 1), Gpu("a", 2), Gpu("B", 3));

        Assert.Equal("aBC", Names());
        Assert.Equal(EngineColumn.Name, list.SortColumn);
        Assert.Equal(SortDirection.Down, list.SortDirection);
    }

    [Fact]
    public void SortBy_TheNameTwoTimes_TurnsTheOrder()
    {
        Read(Gpu("B", 1), Gpu("A", 2), Gpu("C", null));

        list.SortBy(EngineColumn.Name);
        Assert.Equal("CBA", Names());
        Assert.Equal(SortDirection.Up, list.SortDirection);
        list.SortBy(EngineColumn.Name);
        Assert.Equal("ABC", Names());
        Assert.Equal(SortDirection.Down, list.SortDirection);
    }

    // B is the highest number, D has a report without the number, and E has no report.
    [Theory]
    [InlineData(EngineColumn.GpuPercent, "BACDE", "CABDE")]
    [InlineData(EngineColumn.VramUsed, "BACDE", "CABDE")]
    [InlineData(EngineColumn.CpuPercent, "BACDE", "CABDE")]
    [InlineData(EngineColumn.SlowestFrame, "BACDE", "CABDE")]
    [InlineData(EngineColumn.FramesPerSecond, "DECAB", "BACDE")]
    public void SortBy_ANumberTwoTimes_ShowsTheWorstFirstThenTurns(EngineColumn column, string down, string up)
    {
        Read(Engine("E", null), Engine("D", ReportWith(column, null)), Engine("C", ReportWith(column, 10)),
            Engine("B", ReportWith(column, 30)), Engine("A", ReportWith(column, 20)));

        for (var round = 1; round <= 2; round++)
        {
            list.SortBy(column);
            Assert.Equal(down, Names());
            Assert.Equal((column, SortDirection.Down), (list.SortColumn, list.SortDirection));
            list.SortBy(column);
            Assert.Equal(up, Names());
            Assert.Equal((column, SortDirection.Up), (list.SortColumn, list.SortDirection));
        }

        // Another column starts with its first order again.
        list.SortBy(EngineColumn.Name);
        Assert.Equal("ABCDE", Names());
    }

    // B says Other version, so its line shows no number.
    [Theory]
    [InlineData(EngineColumn.GpuPercent, "CAB", "ACB")]
    [InlineData(EngineColumn.FramesPerSecond, "BAC", "CAB")]
    public void SortBy_WithAnEngineOfAnotherVersion_TakesItAsAnEngineWithNoNumber(EngineColumn column, string down, string up)
    {
        Read(Engine("A", ReportWith(column, 10)), Engine("B", ReportWith(column, 30)) with { Protocol = SyncProtocol.Version + 1 },
            Engine("C", ReportWith(column, 20)));

        for (var round = 1; round <= 2; round++)
        {
            list.SortBy(column);
            Assert.Equal(down, Names());
            list.SortBy(column);
            Assert.Equal(up, Names());
        }
    }

    // The column shows GB, so 6 GB of 24 is above 5 GB of 8.
    [Fact]
    public void SortBy_TheVram_ComparesTheUsedMemory()
    {
        Read(Engine("A", new EngineReport { VramUsed = 5, VramTotal = 8 }), Engine("B", new EngineReport { VramUsed = 6, VramTotal = 24 }));

        list.SortBy(EngineColumn.VramUsed);

        Assert.Equal("BA", Names());
    }

    [Fact]
    public void SortBy_WithEqualNumbers_GoesByNameThenByMachine()
    {
        Read(Gpu("B", 5) with { PeerID = "1", Host = "PC-2" }, Gpu("B", 5) with { PeerID = "2", Host = "PC-1" }, Gpu("A", 5), Gpu("C", 9));

        list.SortBy(EngineColumn.GpuPercent);
        Assert.Equal("CABB", Names());
        Assert.Equal(["PC-1", "PC-2"], list.Others.Skip(2).Select(row => row.Host));
        list.SortBy(EngineColumn.GpuPercent);
        Assert.Equal("ABBC", Names());
        Assert.Equal(["PC-1", "PC-2"], list.Others.Skip(1).Take(2).Select(row => row.Host));

        list.SortBy(EngineColumn.Name);
        list.SortBy(EngineColumn.Name);
        Assert.Equal("CBBA", Names());
        Assert.Equal(["PC-1", "PC-2"], list.Others.Skip(1).Take(2).Select(row => row.Host));
    }

    [Fact]
    public void Tick_AfterNewNumbers_MakesTheOrderAgainAfterTenSeconds()
    {
        Read(Gpu("A", 30), Gpu("B", 20), Gpu("C", 10));
        list.SortBy(EngineColumn.GpuPercent);

        for (var round = 1; round <= 2; round++)
        {
            Read(Gpu("A", 10), Gpu("B", 20), Gpu("C", 30));
            for (var number = 0; number < 3; number++)
                Read(Gpu("A", 10), Gpu("B", 20), Gpu("C", 30));
            TickFor(Second);
            Assert.Equal("ABC", Names());
            TickFor(Second);
            Assert.Equal("CBA", Names());

            // A press starts the time again.
            Read(Gpu("A", 30), Gpu("B", 20), Gpu("C", 10));
            list.SortBy(EngineColumn.Name);
            list.SortBy(EngineColumn.GpuPercent);
            Assert.Equal("ABC", Names());
        }
    }

    [Fact]
    public void HoldOrder_WhileNumbersChange_WaitsUntilThePointerLeft()
    {
        Read(Gpu("A", 30), Gpu("B", 20));
        list.SortBy(EngineColumn.GpuPercent);

        for (var round = 1; round <= 2; round++)
        {
            list.HoldOrder();
            for (var number = 0; number < 20; number++)
                Read(Gpu("A", 10), Gpu("B", 20));
            Assert.Equal("AB", Names());

            list.ReleaseOrder();
            Assert.Equal("AB", Names());
            TickFor(Second);
            Assert.Equal("BA", Names());

            Read(Gpu("A", 30), Gpu("B", 20));
            TickFor(10 * Second);
            Assert.Equal("AB", Names());
        }
    }

    // Two panels can show the engines. Each has its own list with the pointer over it or not.
    [Fact]
    public void ReleaseOrder_OfOneOfTwoLists_LeavesTheHoldOfTheOther()
    {
        Read(Gpu("A", 30), Gpu("B", 20));
        list.SortBy(EngineColumn.GpuPercent);

        for (var round = 1; round <= 2; round++)
        {
            list.HoldOrder();
            list.HoldOrder();
            list.ReleaseOrder();
            for (var number = 0; number < 20; number++)
                Read(Gpu("A", 10), Gpu("B", 20));
            Assert.Equal("AB", Names());

            list.ReleaseOrder();
            TickFor(Second);
            Assert.Equal("BA", Names());

            Read(Gpu("A", 30), Gpu("B", 20));
            TickFor(10 * Second);
            Assert.Equal("AB", Names());
        }
    }

    [Fact]
    public void SortBy_WhileTheOrderIsHeld_SortsAtOnce()
    {
        Read(Gpu("A", 10), Gpu("B", 20));
        list.HoldOrder();

        list.SortBy(EngineColumn.GpuPercent);

        Assert.Equal("BA", Names());
    }

    [Fact]
    public void AddReading_WithANewLine_PutsItInItsPlace()
    {
        Read(Gpu("A", 30), Gpu("C", 10));
        list.SortBy(EngineColumn.GpuPercent);
        changes.Clear();

        Read(Gpu("A", 30), Gpu("C", 10), Gpu("B", 20));

        Assert.Equal("ABC", Names());
        Assert.Equal([NotifyCollectionChangedAction.Add], changes);
    }

    // The new line waits at the end. It does not wait for the 10 s after the pointer left.
    [Fact]
    public void AddReading_WithANewLineUnderThePointer_PutsItAtTheEndUntilThePointerLeft()
    {
        Read(Gpu("D", 1), Gpu("E", 1));

        foreach (var name in new[] { "C", "B" })
        {
            var before = list.Others.ToArray();
            var peers = list.Others.Select(row => Gpu(row.Name, 1)).Append(Gpu(name, 1)).ToArray();
            list.HoldOrder();
            changes.Clear();
            Read(peers);
            Read(peers);
            Assert.Equal(before, list.Others.SkipLast(1));
            Assert.Equal(name, list.Others[^1].Name);
            Assert.Equal([NotifyCollectionChangedAction.Add], changes);

            list.ReleaseOrder();
            TickFor(Second);
            Assert.Equal(name, list.Others[0].Name);
        }

        Assert.Equal("BCDE", Names());
    }

    // A lost engine has no number, so the order puts it at the end. With its number it goes back.
    [Fact]
    public void AddReading_WithAReturnedLine_MovesItToItsPlace()
    {
        Read(Gpu("A", 30), Gpu("B", 20), Gpu("C", 10));
        list.SortBy(EngineColumn.GpuPercent);
        var row = list.Others[0];

        for (var round = 1; round <= 2; round++)
        {
            Read(Gpu("B", 20), Gpu("C", 10));
            Assert.Equal("ABC", Names());
            for (var number = 0; number < 6; number++)
                Read(Gpu("B", 20), Gpu("C", 10));
            Assert.Equal("BCA", Names());

            changes.Clear();
            Read(Gpu("A", 30), Gpu("B", 20), Gpu("C", 10));
            Assert.Equal("ABC", Names());
            Assert.Same(row, list.Others[0]);
            Assert.Empty(changes);
        }
    }

    [Fact]
    public void AddReading_WithAReturnedLineUnderThePointer_LeavesItUntilThePointerLeft()
    {
        Read(Gpu("A", 30), Gpu("B", 20));
        list.SortBy(EngineColumn.GpuPercent);
        for (var number = 0; number < 7; number++)
            Read(Gpu("B", 20));
        Assert.Equal("BA", Names());

        list.HoldOrder();
        Read(Gpu("A", 30), Gpu("B", 20));
        Assert.Equal("BA", Names());
        list.ReleaseOrder();
        TickFor(Second);
        Assert.Equal("AB", Names());
    }

    // Every line says Unknown, so no line has a number to sort by.
    [Fact]
    public void Tick_WithNoReading_OrdersTheLinesByName()
    {
        Read(Gpu("A", 10), Gpu("B", 20));
        list.SortBy(EngineColumn.GpuPercent);
        Assert.Equal("BA", Names());

        TickFor(20 * Second);

        Assert.Equal("AB", Names());
    }

    [Fact]
    public void Others_WithTwoPrimaries_HoldTheSecond()
    {
        Read(Primary("B"), Gpu("C", 1), Primary("A"));

        Assert.Equal("A", list.Primary?.Name);
        Assert.Equal("BC", Names());
    }

    [Fact]
    public void Others_WhenAnotherEngineBecomesPrimary_ChangePlacesWithIt()
    {
        Read(Primary("A"), Gpu("B", 1), Gpu("C", 1));
        var rows = list.Rows.ToArray();
        Assert.Equal("BC", Names());

        for (var round = 1; round <= 2; round++)
        {
            changes.Clear();
            Read(Gpu("A", 1), Primary("B"), Gpu("C", 1));
            Assert.Equal("AC", Names());
            Assert.Empty(changes);
            Read(Primary("A"), Gpu("B", 1), Gpu("C", 1));
            Assert.Equal("BC", Names());
        }

        Assert.All(list.Others, row => Assert.Contains(row, rows));
    }

    [Fact]
    public void RemoveLost_OfALine_TakesOutOnlyThatLine()
    {
        Read(Gpu("A", 1), Gpu("B", 1), Gpu("C", 1));
        Read(Gpu("A", 1), Gpu("C", 1));
        changes.Clear();

        list.RemoveLost(list.Others[1]);

        Assert.Equal("AC", Names());
        Assert.Equal([NotifyCollectionChangedAction.Remove], changes);
        list.Clear();
        Assert.Empty(list.Others);
        Assert.Empty(list.Slots);
    }

    [Fact]
    public void Selected_InANewOrder_StaysWithItsEngine()
    {
        Read(Gpu("A", 30), Gpu("B", 20), Gpu("C", 10));
        list.SelectedSlot = list.Slots[0];
        var row = list.Selected;
        Assert.Equal("A", row?.Name);

        for (var round = 1; round <= 2; round++)
        {
            list.SortBy(EngineColumn.Name);
            Assert.Same(row, list.Selected);
            Assert.Same(list.Slots[Names().IndexOf('A')], list.SelectedSlot);
        }
    }

    [Fact]
    public void Selected_WhenItsEngineLeavesTheList_IsEmpty()
    {
        for (var round = 1; round <= 2; round++)
        {
            Read(Gpu("A", 1), Gpu("B", 1));
            list.Selected = list.Others[1];
            Read(Gpu("A", 1));
            Assert.Equal("B", list.Selected?.Name);

            list.RemoveLost(list.Others[1]);

            Assert.Null(list.Selected);
            Assert.Null(list.SelectedSlot);
        }
    }

    [Fact]
    public void Seek_ThePrimary_KeepsItSelectedUntilALineIsSelected()
    {
        Read(Primary("A"), Engine("B", null), Engine("C", null));
        for (var round = 1; round <= 2; round++)
        {
            list.Seek(list.Primary!);
            Assert.True(list.IsPrimarySelected);
            Assert.Null(list.SelectedSlot);

            // The list on the screen writes the null back.
            list.SelectedSlot = null;
            list.SortBy(EngineColumn.Name);
            Read(Primary("A"), Engine("B", null), Engine("C", null));
            Assert.Same(list.Primary, list.Selected);

            list.SelectedSlot = list.Slots[1];
            Assert.False(list.IsPrimarySelected);
            list.SelectedSlot = null;
            Assert.Null(list.Selected);
        }
    }

    [Fact]
    public void Selected_WhenThePrimaryChanges_StaysWithItsEngine()
    {
        Read(Primary("A"), Engine("B", null));
        var row = list.Primary!;
        list.Seek(row);
        for (var round = 1; round <= 2; round++)
        {
            Read(Engine("A", null), Primary("B"));
            Assert.False(list.IsPrimarySelected);
            Assert.Same(row, list.SelectedSlot?.Engine);

            Read(Primary("A"), Engine("B", null));
            Assert.True(list.IsPrimarySelected);
            Assert.Same(row, list.Selected);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Selected_WhenThePrimaryGoesAway_IsEmpty(bool isRemoved)
    {
        for (var round = 1; round <= 2; round++)
        {
            Read(Primary("A"), Engine("B", null));
            Read(Engine("B", null));
            list.Seek(list.Primary!);

            if (isRemoved)
                list.RemoveLost(list.Primary!);
            else
                list.Clear();

            Assert.Null(list.Selected);
            Assert.False(list.IsPrimarySelected);
        }
    }

    [Fact]
    public void Seek_TheSameEngineTwoTimes_AsksForItsLineEachTime()
    {
        Read(Gpu("A", 1));
        var asked = 0;
        list.SeekRequested += (_, _) =>
        {
            Assert.Same(list.Rows[0], list.Selected);
            asked++;
        };

        list.Seek(list.Rows[0]);
        list.Seek(list.Rows[0]);

        Assert.Equal(2, asked);
    }

    // Many random orders, with equal numbers and missing ones.
    [Fact]
    public void SortBy_OfAnyNumbers_KeepsTheLinesAndChangesTheirEngines()
    {
        var random = new Random(1);
        PeerInfo[] NewNumbers() => Enumerable.Range(0, 43)
            .Select(number => Gpu($"{number:00}", random.Next(5) == 0 ? null : random.Next(30))).ToArray();
        Read(NewNumbers());
        var rows = list.Others.ToHashSet();

        for (var round = 0; round < 100; round++)
        {
            changes.Clear();
            var engines = NewNumbers();
            Read(engines);
            list.SortBy(EngineColumn.GpuPercent);

            var numbers = engines.OrderBy(engine => engine.Report!.GpuPercent is null);
            var sorted = list.SortDirection == SortDirection.Down
                ? numbers.ThenByDescending(engine => engine.Report!.GpuPercent)
                : numbers.ThenBy(engine => engine.Report!.GpuPercent);
            Assert.Equal(sorted.ThenBy(engine => engine.Name).Select(engine => engine.Name), list.Others.Select(row => row.Name));
            Assert.Equal(list.Others, list.Slots.Select(slot => slot.Engine));
            Assert.Empty(changes);
            Assert.True(rows.SetEquals(list.Others));
        }
    }
}
