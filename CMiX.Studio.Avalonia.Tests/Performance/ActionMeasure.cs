// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using System.Globalization;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures one action of the Studio: warms up, repeats the action and adds one line to the result file.
internal sealed class ActionMeasure
{
    private const int WarmUpCalls = 3;

    public required string Project { get; init; }
    public required string Name { get; init; }

    // Prepare, Act and Check get the number of the call, from 0. The warm up calls count too. Only Act is measured.
    public Action<int> Prepare { get; init; } = _ => { };
    public required Action<int> Act { get; init; }

    // Checks that the action did its work. It can also take the action back.
    public Action<int> Check { get; init; } = _ => { };

    public TimeProvider Time { get; init; } = TimeProvider.System;
    public string? ResultFolder { get; init; } = Environment.GetEnvironmentVariable(MeasureFactAttribute.Variable);

    // One file for each test run.
    public string ResultFile
    {
        get
        {
            if (string.IsNullOrWhiteSpace(ResultFolder))
                throw new InvalidOperationException($"Set {MeasureFactAttribute.Variable} to the folder of the result file.");

            using var process = Process.GetCurrentProcess();
            return Path.Combine(ResultFolder, $"measures-{process.StartTime:yyyyMMdd-HHmmss}.tsv");
        }
    }

    // Two lines for one action. The first line ends when the first frame can draw and the next input can run. The second line holds
    // the work that waits for it, as the bodies of the cards. The action runs no jobs of its own.
    public static IReadOnlyList<ActionMeasure> InTwoParts(string project, string name, Action<int> prepare, Action act, Action<int> check) =>
    [
        new()
        {
            Project = project,
            Name = $"{name}, until the first frame",
            Prepare = prepare,
            Act = _ =>
            {
                act();
                Dispatcher.UIThread.RunJobs(DispatcherPriority.Input);
            },
        },
        new() { Project = project, Name = $"{name}, until every card shows", Act = _ => TestServiceProviderFactory.Pump(), Check = check },
    ];

    public MeasureResult Run() => RunInTurn([this])[0];

    // For actions that follow each other, as a drop, its undo and its redo. One turn calls each action once.
    // The slowest action gives the number of turns.
    public static IReadOnlyList<MeasureResult> RunInTurn(IReadOnlyList<ActionMeasure> actions)
    {
        var files = actions.Select(action => action.ResultFile).ToList();
        var warmUp = MeasureTurns(actions, 0, WarmUpCalls);

        // The garbage of the warm up and of the action before is not part of the measure.
        GC.Collect();
        var slowest = actions.Select((_, i) => warmUp.Min(turn => turn[i].Time)).Max();
        var turns = MeasureTurns(actions, WarmUpCalls, CallsFor(slowest));

        var results = actions.Select((_, i) => ResultOf(turns.Select(turn => turn[i]).ToList())).ToList();
        for (var i = 0; i < actions.Count; i++)
            actions[i].Write(results[i], files[i]);
        return results;
    }

    // For an action whose first call counts, or that is slow to prepare: this number of calls, with no warm up and no collection before them.
    public MeasureResult RunWithNoWarmUp(int calls)
    {
        var file = ResultFile;
        var result = ResultOf(MeasureTurns([this], 0, calls).Select(turn => turn[0]).ToList());
        Write(result, file);
        return result;
    }

    // Calls the actions with no result, so their code is fast in the measures after it. A small project is enough.
    public static void WarmUp(IReadOnlyList<ActionMeasure> actions, int turns) => MeasureTurns(actions, 0, turns);

    private static List<Call[]> MeasureTurns(IReadOnlyList<ActionMeasure> actions, int first, int count) =>
        Enumerable.Range(first, count).Select(number => actions.Select(action => action.MeasureCall(number)).ToArray()).ToList();

    private static int CallsFor(TimeSpan time)
    {
        if (time > TimeSpan.FromSeconds(1))
            return 5;
        if (time >= TimeSpan.FromMilliseconds(10))
            return 30;
        return 100;
    }

    private Call MeasureCall(int number)
    {
        Prepare(number);

        var collections = GC.CollectionCount(0);
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        var start = Time.GetTimestamp();
        Act(number);
        var time = Time.GetElapsedTime(start);
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        collections = GC.CollectionCount(0) - collections;

        Check(number);
        return new Call(time, collections, bytes);
    }

    private static MeasureResult ResultOf(List<Call> calls)
    {
        var times = calls.Select(call => call.Time).Order().ToList();
        return new MeasureResult
        {
            Calls = calls.Count,
            Median = MedianOf(times),
            Percentile95 = Percentile95Of(times),
            Slowest = times[^1],
            Collections = calls.Sum(call => call.Collections),
            BytesPerCall = calls.Sum(call => call.Bytes) / calls.Count,
        };
    }

    private static TimeSpan MedianOf(List<TimeSpan> sorted)
    {
        var middle = sorted.Count / 2;
        if (sorted.Count % 2 == 1)
            return sorted[middle];
        return (sorted[middle - 1] + sorted[middle]) / 2;
    }

    // The shortest measured time that at least 95 % of the calls do not exceed. With less than 20 calls it is the slowest call.
    private static TimeSpan Percentile95Of(List<TimeSpan> sorted)
    {
        var rank = (sorted.Count * 95 + 99) / 100;
        return sorted[rank - 1];
    }

    private void Write(MeasureResult result, string file)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        if (!File.Exists(file))
            File.WriteAllText(file, "Project\tAction\tCalls\tMedian ms\t95th percentile ms\tSlowest ms\tCollections\tKB per call" + Environment.NewLine);

        var line = string.Create(CultureInfo.InvariantCulture,
            $"{Project}\t{Name}\t{result.Calls}\t{result.Median.TotalMilliseconds:F3}\t{result.Percentile95.TotalMilliseconds:F3}\t{result.Slowest.TotalMilliseconds:F3}\t{result.Collections}\t{result.BytesPerCall / 1024.0:F1}");
        File.AppendAllText(file, line + Environment.NewLine);
    }

    private readonly record struct Call(TimeSpan Time, int Collections, long Bytes);
}
