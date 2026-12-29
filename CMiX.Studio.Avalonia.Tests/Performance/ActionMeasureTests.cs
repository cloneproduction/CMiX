// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

public class ActionMeasureTests : IDisposable
{
    private const int WarmUpCalls = 3;

    private readonly FakeTimeProvider time = new();
    private readonly TempFolder folder = TempFolder.PathOnly("measures");

    public void Dispose() => folder.Dispose();

    private void Wait(double milliseconds) => time.Now += (long)(milliseconds * time.TimestampFrequency / 1000);

    private ActionMeasure Measure(Action<int> act) =>
        new() { Project = "small", Name = "wait", Act = act, Time = time, ResultFolder = folder.Path };

    [AvaloniaTheory]
    [InlineData(9, 100)]
    [InlineData(10, 30)]
    [InlineData(1000, 30)]
    [InlineData(1001, 5)]
    public void Run_AnActionOfThisTime_RepeatsThisOften(int milliseconds, int calls)
    {
        var acts = 0;

        var result = Measure(_ => { acts++; Wait(milliseconds); }).Run();

        Assert.Equal(calls, result.Calls);
        Assert.Equal(calls + WarmUpCalls, acts);
    }

    [AvaloniaFact]
    public void Run_ASlowFirstCall_IsNotInTheResult()
    {
        var result = Measure(number =>
        {
            if (number == 0)
                Wait(2000);
            else
                Wait(1);
        }).Run();

        Assert.Equal(100, result.Calls);
        Assert.Equal(1, result.Slowest.TotalMilliseconds);
    }

    [AvaloniaFact]
    public void Run_OneSlowCallAmongFastCalls_GivesTheMedianAndTheSlowest()
    {
        var result = Measure(number =>
        {
            if (number == 50)
                Wait(80);
            else
                Wait(2);
        }).Run();

        Assert.Equal(2, result.Median.TotalMilliseconds);
        Assert.Equal(80, result.Slowest.TotalMilliseconds);
    }

    // The calls 3 to 102 take 1 to 100 units of time, so the two middle calls take 50 and 51.
    [AvaloniaFact]
    public void Run_AnEvenNumberOfCalls_GivesTheMiddleOfTheTwoMiddleTimes()
    {
        var result = Measure(number => Wait(Math.Max(number - 2, 1) * 0.05)).Run();

        Assert.Equal(2.525, result.Median.TotalMilliseconds, 3);
    }

    // The first call is the slowest one, so the times are not in order. The calls take 1 to this number of milliseconds.
    [AvaloniaTheory]
    [InlineData(1, 1)]
    [InlineData(5, 5)]
    [InlineData(20, 19)]
    [InlineData(30, 29)]
    [InlineData(100, 95)]
    public void RunWithNoWarmUp_CallsOfDifferentTimes_GivesThe95thPercentile(int calls, int milliseconds)
    {
        var result = Measure(number => Wait(calls - number)).RunWithNoWarmUp(calls);

        Assert.Equal(milliseconds, result.Percentile95.TotalMilliseconds);
        Assert.Equal(calls, result.Slowest.TotalMilliseconds);
    }

    [AvaloniaFact]
    public void RunWithNoWarmUp_CallsOfDifferentTimes_WritesThe95thPercentileBetweenTheMedianAndTheSlowest()
    {
        var measure = Measure(number => Wait(number + 1));

        measure.RunWithNoWarmUp(100);

        var lines = File.ReadAllLines(measure.ResultFile);
        Assert.Equal("Project\tAction\tCalls\tMedian ms\t95th percentile ms\tSlowest ms\tCollections\tKB per call", lines[0]);
        Assert.StartsWith("small\twait\t100\t50.500\t95.000\t100.000\t", lines[1]);
    }

    [AvaloniaFact]
    public void Run_WithAPreparationAndACheck_CallsThemInOrderAndDoesNotMeasureThem()
    {
        var steps = new List<string>();
        var measure = new ActionMeasure
        {
            Project = "small",
            Name = "wait",
            Prepare = number => { steps.Add($"prepare {number}"); Wait(500); GC.KeepAlive(new byte[1_000_000]); },
            Act = number => { steps.Add($"act {number}"); Wait(2); },
            Check = number => { steps.Add($"check {number}"); Wait(500); GC.KeepAlive(new byte[1_000_000]); },
            Time = time,
            ResultFolder = folder.Path,
        };

        var result = measure.Run();

        Assert.Equal(["prepare 0", "act 0", "check 0", "prepare 1"], steps.Take(4));
        Assert.Equal(2, result.Slowest.TotalMilliseconds);
        Assert.InRange(result.BytesPerCall, 0, 10_000);
    }

    [AvaloniaFact]
    public void Run_AnActionThatAllocates_GivesTheBytesOfOneCall()
    {
        var result = Measure(_ => GC.KeepAlive(new byte[100_000])).Run();

        Assert.InRange(result.BytesPerCall, 100_000, 110_000);
    }

    [AvaloniaFact]
    public void Run_AnActionThatCollects_CountsTheCollections()
    {
        var result = Measure(_ => { Wait(2000); GC.Collect(0); }).Run();

        Assert.True(result.Collections >= 5, $"{result.Collections} collections were counted.");
    }

    [AvaloniaFact]
    public void Run_ACheckThatFails_WritesNoLine()
    {
        var measure = new ActionMeasure
        {
            Project = "small",
            Name = "wait",
            Act = _ => { },
            Check = _ => Assert.Fail("The action did nothing."),
            ResultFolder = folder.Path,
        };

        Assert.ThrowsAny<Exception>(measure.Run);

        Assert.False(File.Exists(measure.ResultFile));
    }

    [AvaloniaFact]
    public void Run_TwoActions_WritesOneHeaderAndTwoLines()
    {
        var measure = Measure(_ => Wait(2.5));

        measure.Run();
        measure.Run();

        var lines = File.ReadAllLines(measure.ResultFile);
        Assert.Equal(3, lines.Length);
        Assert.StartsWith("Project\tAction\tCalls\t", lines[0]);
        Assert.All(lines.Skip(1), line => Assert.StartsWith("small\twait\t100\t2.500\t2.500\t", line));
    }

    [AvaloniaFact]
    public void RunInTurn_TwoActions_CallsThemOneAfterTheOther()
    {
        var steps = new List<string>();

        ActionMeasure.RunInTurn([Measure(number => steps.Add($"first {number}")), Measure(number => steps.Add($"second {number}"))]);

        Assert.Equal(["first 0", "second 0", "first 1", "second 1"], steps.Take(4));
    }

    [AvaloniaFact]
    public void RunInTurn_AFastAndASlowAction_RepeatsBothAsTheSlowOneAndMeasuresEach()
    {
        var results = ActionMeasure.RunInTurn([Measure(_ => Wait(2)), Measure(_ => Wait(50))]);

        Assert.Equal([30, 30], results.Select(result => result.Calls));
        Assert.Equal([2.0, 50.0], results.Select(result => result.Median.TotalMilliseconds));
    }

    [AvaloniaFact]
    public void WarmUp_TwoActions_CallsThemInTurnAndWritesNoFile()
    {
        var steps = new List<string>();
        var first = Measure(number => steps.Add($"first {number}"));

        ActionMeasure.WarmUp([first, Measure(number => steps.Add($"second {number}"))], 2);

        Assert.Equal(["first 0", "second 0", "first 1", "second 1"], steps);
        Assert.False(File.Exists(first.ResultFile));
    }

    [AvaloniaFact]
    public void RunWithNoWarmUp_OneCall_MeasuresTheFirstCallAndWritesOneLine()
    {
        var measure = Measure(number => Wait(number == 0 ? 200 : 1));

        var result = measure.RunWithNoWarmUp(1);

        Assert.Equal(1, result.Calls);
        Assert.Equal(200, result.Median.TotalMilliseconds);
        Assert.StartsWith("small\twait\t1\t200.000\t200.000\t", File.ReadAllLines(measure.ResultFile)[1]);
    }

    [AvaloniaFact]
    public void RunWithNoWarmUp_SeveralCalls_CallsTheActionThisOften()
    {
        var acts = 0;

        var result = Measure(_ => { acts++; Wait(2); }).RunWithNoWarmUp(7);

        Assert.Equal(7, result.Calls);
        Assert.Equal(7, acts);
    }

    [AvaloniaFact]
    public void Run_WithNoFolder_FailsBeforeTheAction()
    {
        var acts = 0;
        var measure = new ActionMeasure { Project = "small", Name = "wait", Act = _ => acts++, ResultFolder = null };

        Assert.Throws<InvalidOperationException>(measure.Run);

        Assert.Equal(0, acts);
    }
}
