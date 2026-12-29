// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

public class FrameMeasureTests : IDisposable
{
    private readonly FakeTimeProvider time = new();
    private readonly TempFolder folder = TempFolder.PathOnly("frames");
    private readonly FrameMeasure measure;

    public FrameMeasureTests()
    {
        measure = new FrameMeasure { Project = "small", Scene = "wait", Time = time, ResultFolder = folder.Path };
        measure.StartCycle();
    }

    public void Dispose() => folder.Dispose();

    private void Pass(double milliseconds) => time.Now += (long)(milliseconds * time.TimestampFrequency / 1000);

    private void Frame(double milliseconds)
    {
        measure.Step("work", () => Pass(milliseconds));
        measure.EndFrame();
    }

    private static double Milliseconds(TimeSpan span) => Math.Round(span.TotalMilliseconds, 3);

    [Fact]
    public void Step_AWaitInTheStep_IsNotInTheTime()
    {
        measure.Step("work", () =>
        {
            Pass(2);
            measure.Wait(() => Pass(100));
            Pass(3);
        });
        measure.EndFrame();

        Assert.Equal(5, Milliseconds(measure.Frames[0].Cost.Time));
    }

    [Fact]
    public void Step_AStepInAStep_CountsOnceInTheFrame()
    {
        measure.Step("outer", () =>
        {
            Pass(2);
            measure.Step("inner", () =>
            {
                Pass(10);
                measure.Wait(() => Pass(100));
            });
        });
        measure.EndFrame();

        var frame = measure.Frames[0];
        Assert.Equal(2, Milliseconds(frame.Steps.Single(step => step.Name == "outer").Cost.Time));
        Assert.Equal(10, Milliseconds(frame.Steps.Single(step => step.Name == "inner").Cost.Time));
        Assert.Equal(12, Milliseconds(frame.Cost.Time));
    }

    // The frames take 1 to 20 ms.
    [Fact]
    public void Result_FramesThatGetSlower_GivesTheMedianTheSlowestAndTheTwoEnds()
    {
        for (var frame = 1; frame <= 20; frame++)
            Frame(frame);

        var result = measure.Result();

        Assert.Equal(20, result.Frames);
        Assert.Equal(10.5, Milliseconds(result.Median));
        Assert.Equal(20, Milliseconds(result.Slowest));
        Assert.Equal(4, result.FramesOverLimit);
        Assert.Equal(1.5, Milliseconds(result.First));
        Assert.Equal(19.5, Milliseconds(result.Last));
    }

    // Two cycles: the frames take 2, 4 and 90 ms, then 3, 5 and 70 ms.
    [Fact]
    public void Result_TwoCycles_GivesTheMedianOfEachOne()
    {
        Frame(2);
        Frame(4);
        Frame(90);
        measure.StartCycle();
        Frame(3);
        Frame(5);
        Frame(70);

        var result = measure.Result();

        Assert.Equal(4, Milliseconds(result.FirstCycle));
        Assert.Equal(5, Milliseconds(result.LastCycle));
    }

    [Fact]
    public void Add_FramesOfAnotherScene_KeepsTheirStepsAndGivesNewNumbers()
    {
        Frame(2);
        Frame(80);
        var other = new FrameMeasure { Project = "small", Scene = "slow frames" };

        other.Add(measure.Frames[1]);
        other.Add(measure.Frames[0]);

        Assert.Equal([0, 1], other.Frames.Select(frame => frame.Number));
        Assert.Equal([80.0, 2.0], other.Frames.Select(frame => Milliseconds(frame.Cost.Time)));
        Assert.Equal("work", Assert.Single(other.Frames[0].Steps).Name);
    }

    [Fact]
    public void Write_ASlowFrame_IsTheFirstSlowFrameWithItsActions()
    {
        Frame(2);
        Frame(80);
        Frame(3);

        measure.Write();

        var lines = File.ReadAllLines(Assert.Single(Directory.GetFiles(folder.Path, "slowest-frames-*.tsv")));
        Assert.StartsWith("small\twait\t1\t80.0\t", lines[1]);
        Assert.EndsWith("work 80.0", lines[1]);
    }
}
