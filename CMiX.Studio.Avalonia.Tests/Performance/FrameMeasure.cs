// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using System.Globalization;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures the frames of one scene. A frame holds one step of each action that runs. A wait in a step is not in the time.
internal sealed class FrameMeasure
{
    private const int SlowFramesInTheFile = 5;

    // One frame at 60 Hz.
    private static readonly TimeSpan Limit = TimeSpan.FromMilliseconds(16);

    private readonly List<MeasuredFrame> frames = [];
    private readonly List<FrameStep> steps = [];
    private readonly List<int> cycleStarts = [];

    // The waits and the inner steps of the step that runs.
    private FrameCost excluded;

    public required string Project { get; init; }
    public required string Scene { get; init; }
    public TimeProvider Time { get; init; } = TimeProvider.System;
    public string? ResultFolder { get; init; } = Environment.GetEnvironmentVariable(MeasureFactAttribute.Variable);

    public IReadOnlyList<MeasuredFrame> Frames => frames;

    // A step in a step is a step of its own, and its cost is not in the outer one.
    public void Step(string name, Action act)
    {
        var outer = excluded;
        excluded = default;
        var before = Now();
        try
        {
            act();
        }
        finally
        {
            var total = Now() - before;
            steps.Add(new FrameStep(name, total - excluded));
            excluded = outer + total;
        }
    }

    public void Wait(Action wait)
    {
        var before = Now();
        wait();
        excluded += Now() - before;
    }

    // The next frame is the first one of a cycle.
    public void StartCycle() => cycleStarts.Add(frames.Count);

    public void EndFrame()
    {
        frames.Add(new MeasuredFrame(frames.Count, [.. steps]));
        steps.Clear();
        excluded = default;
    }

    // A frame of another scene.
    public void Add(MeasuredFrame frame) => frames.Add(frame with { Number = frames.Count });

    public FrameResult Result()
    {
        var times = frames.Select(frame => frame.Cost.Time).ToList();
        var tenth = Math.Max(1, frames.Count / 10);
        return new FrameResult
        {
            Frames = frames.Count,
            Median = MedianOf(times),
            Slowest = times.Max(),
            FramesOverLimit = times.Count(time => time > Limit),
            Collections = frames.Sum(frame => frame.Cost.Collections),
            BytesPerFrame = frames.Sum(frame => frame.Cost.Bytes) / frames.Count,
            First = MeanOf(times.Take(tenth).ToList()),
            Last = MeanOf(times.TakeLast(tenth).ToList()),
            FirstCycle = MedianOf(TimesOfCycle(0)),
            LastCycle = MedianOf(TimesOfCycle(cycleStarts.Count - 1)),
        };
    }

    private List<TimeSpan> TimesOfCycle(int cycle)
    {
        var end = cycle + 1 < cycleStarts.Count ? cycleStarts[cycle + 1] : frames.Count;
        return frames.Take(end).Skip(cycleStarts[cycle]).Select(frame => frame.Cost.Time).ToList();
    }

    // One line for the scene, one for each of its slowest frames and one for each action.
    public void Write()
    {
        var result = Result();
        Append("frames", "Project\tScene\tFrames\tMedian ms\tSlowest ms\tFrames over 16 ms\tCollections\tKB per frame\tFirst 10 % ms\tLast 10 % ms\tMedian of the first cycle\tMedian of the last cycle",
            string.Create(CultureInfo.InvariantCulture,
                $"{result.Frames}\t{Ms(result.Median)}\t{Ms(result.Slowest)}\t{result.FramesOverLimit}\t{result.Collections}\t{result.BytesPerFrame / 1024.0:F0}\t{Ms(result.First)}\t{Ms(result.Last)}\t{Ms(result.FirstCycle)}\t{Ms(result.LastCycle)}"));

        foreach (var frame in frames.OrderByDescending(frame => frame.Cost.Time).Take(SlowFramesInTheFile))
            Append("slowest-frames", "Project\tScene\tFrame\tMs\tCollections\tActions, with their ms",
                $"{frame.Number}\t{Ms(frame.Cost.Time)}\t{frame.Cost.Collections}\t{frame.Actions}");

        foreach (var action in frames.SelectMany(frame => frame.Steps).GroupBy(step => step.Name))
        {
            var times = action.Select(step => step.Cost.Time).ToList();
            Append("frame-actions", "Project\tScene\tAction\tFrames\tMedian ms\tSlowest ms\tCollections",
                $"{action.Key}\t{times.Count}\t{Ms(MedianOf(times))}\t{Ms(times.Max())}\t{action.Sum(step => step.Cost.Collections)}");
        }
    }

    public void WriteMemory(LoadMemory start, LoadMemory end) =>
        Append("frame-memory", "Project\tScene\tMB at the start\tMB at the end\tIn the store at the start\tIn the store at the end",
            string.Create(CultureInfo.InvariantCulture, $"{start.Megabytes:F1}\t{end.Megabytes:F1}\t{start.InTheStore:F1}\t{end.InTheStore:F1}"));

    private FrameCost Now() => new(Time.GetElapsedTime(0), GC.CollectionCount(0), GC.GetAllocatedBytesForCurrentThread());

    private static string Ms(TimeSpan time) => time.TotalMilliseconds.ToString("F1", CultureInfo.InvariantCulture);

    private static TimeSpan MeanOf(List<TimeSpan> times) => times.Aggregate(TimeSpan.Zero, (sum, time) => sum + time) / times.Count;

    private static TimeSpan MedianOf(List<TimeSpan> times)
    {
        var sorted = times.Order().ToList();
        return (sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2;
    }

    // The files have the time of the test run in their names, as the file of ActionMeasure.
    private void Append(string kind, string header, string numbers)
    {
        if (string.IsNullOrWhiteSpace(ResultFolder))
            throw new InvalidOperationException($"Set {MeasureFactAttribute.Variable} to the folder of the result files.");

        Directory.CreateDirectory(ResultFolder);
        using var process = Process.GetCurrentProcess();
        var file = Path.Combine(ResultFolder, $"{kind}-{process.StartTime:yyyyMMdd-HHmmss}.tsv");
        if (!File.Exists(file))
            File.WriteAllText(file, header + Environment.NewLine);
        File.AppendAllText(file, $"{Project}\t{Scene}\t{numbers}{Environment.NewLine}");
    }
}
