// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using System.Globalization;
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

    public MeasureResult Run()
    {
        var file = ResultFile;
        var warmUp = Enumerable.Range(0, WarmUpCalls).Select(MeasureCall).ToList();

        // The garbage of the warm up and of the action before is not part of the measure.
        GC.Collect();
        var calls = Enumerable.Range(WarmUpCalls, CallsFor(warmUp.Min(call => call.Time))).Select(MeasureCall).ToList();

        var result = ResultOf(calls);
        Write(result, file);
        return result;
    }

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

    private void Write(MeasureResult result, string file)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        if (!File.Exists(file))
            File.WriteAllText(file, "Project\tAction\tCalls\tMedian ms\tSlowest ms\tCollections\tKB per call" + Environment.NewLine);

        var line = string.Create(CultureInfo.InvariantCulture,
            $"{Project}\t{Name}\t{result.Calls}\t{result.Median.TotalMilliseconds:F3}\t{result.Slowest.TotalMilliseconds:F3}\t{result.Collections}\t{result.BytesPerCall / 1024.0:F1}");
        File.AppendAllText(file, line + Environment.NewLine);
    }

    private readonly record struct Call(TimeSpan Time, int Collections, long Bytes);
}
