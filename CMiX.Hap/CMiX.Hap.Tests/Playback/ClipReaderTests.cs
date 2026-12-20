// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

// The fixtures hold 10 frames. The reader runs with no thread: each Step reads one frame.
public class ClipReaderTests
{
    private const int WindowSize = 4;

    [Theory]
    [InlineData("hap")]
    [InlineData("hapq-chunks4")]
    public void Step_EnoughSteps_HoldsTheWantedFramesAsTheDirectDecodeGivesThem(string name)
    {
        var reader = FixtureClip.OpenReader(name, WindowSize);

        FixtureClip.Fill(reader, [2, 3, 4, 5], 0);

        Assert.Equal([2, 3, 4, 5], FixtureClip.HeldFrames(reader, reader.FrameCount));
        foreach (var frame in new long[] { 2, 3, 4, 5 })
        {
            Assert.True(reader.Window.TryGet(frame, out var decoded));
            Assert.Equal(FixtureClip.DecodeDirectly(name, frame), decoded.Bytes.ToArray());
        }
        Assert.Equal(0, reader.FailureCount);
    }

    [Fact]
    public void Step_OneFrameMissing_ReadsOneFrame()
    {
        var reader = FixtureClip.OpenReader("hap", WindowSize);

        Assert.True(reader.Step([0, 1, 2, 3], 0));

        Assert.Equal(1, reader.Window.Count);
    }

    [Fact]
    public void Step_WindowHoldsEveryWantedFrame_GivesFalse()
    {
        var reader = FixtureClip.OpenReader("hap", WindowSize);
        FixtureClip.Fill(reader, [0, 1, 2, 3], 0);

        Assert.False(reader.Step([0, 1, 2, 3], 0));
    }

    [Fact]
    public void Step_LoopAtTheEnd_HoldsTheFramesAfterTheWrap()
    {
        var reader = FixtureClip.OpenReader("hap", WindowSize);

        FixtureClip.Fill(reader, [8, 9, 0, 1], 0);

        Assert.Equal([0, 1, 8, 9], FixtureClip.HeldFrames(reader, reader.FrameCount));
    }

    [Fact]
    public void Step_SkippingStep_HoldsTheSkippingFrames()
    {
        var reader = FixtureClip.OpenReader("hap", WindowSize);

        FixtureClip.Fill(reader, [0, 3, 6, 9], 0);

        Assert.Equal([0, 3, 6, 9], FixtureClip.HeldFrames(reader, reader.FrameCount));
    }

    [Fact]
    public void Step_PlayheadMoves_DropsThePassedFrames()
    {
        var reader = FixtureClip.OpenReader("hap", WindowSize);
        FixtureClip.Fill(reader, [0, 1, 2, 3], 0);

        FixtureClip.Fill(reader, [2, 3, 4, 5], 0);

        Assert.Equal([2, 3, 4, 5], FixtureClip.HeldFrames(reader, reader.FrameCount));
        Assert.Equal(WindowSize, reader.Pool.RentedCount);
    }

    [Fact]
    public void Step_Seek_DropsTheOldFramesAndKeepsTheBufferOfTheLast()
    {
        var reader = FixtureClip.OpenReader("hap", WindowSize);
        FixtureClip.Fill(reader, [0, 1, 2, 3], 0);

        reader.Step([1, 2, 3, 4], 1);

        Assert.Equal(1, reader.Window.Count);
        Assert.Equal(2, reader.Pool.RentedCount);
        Assert.Equal(1, reader.Window.Generation);
        Assert.True(reader.Window.TryGet(1, out var decoded));
        Assert.Equal(1, decoded.Generation);
    }

    [Fact]
    public void Step_ManyStepsAfterTheFirstFill_AllocatesNoBuffer()
    {
        var reader = FixtureClip.OpenReader("hapq-chunks4", WindowSize);
        FixtureClip.Fill(reader, [0, 1, 2, 3], 0);
        var allocations = reader.Pool.AllocationCount;

        for (var generation = 0; generation < 3; generation++)
        {
            for (long frame = 0; frame < 25; frame++)
                FixtureClip.Fill(reader, FramesFrom(frame, 1 + generation, reader.FrameCount), generation);
        }

        Assert.Equal(allocations, reader.Pool.AllocationCount);
        Assert.True(allocations <= WindowSize + 2, allocations.ToString());
    }

    [Fact]
    public void Step_NoWantedFrame_KeepsOnlyTheLastDecodedFrame()
    {
        var reader = FixtureClip.OpenReader("hap", WindowSize);
        FixtureClip.Fill(reader, [0, 1, 2, 3], 0);

        Assert.False(reader.Step([], 0));

        Assert.True(reader.Window.Contains(3));
        Assert.Equal(1, reader.Window.Count);
        Assert.Equal(1, reader.Pool.RentedCount);
    }

    // The window of frames from the frame, step apart, wrapped at the end of the clip.
    private static long[] FramesFrom(long frame, int step, long frameCount)
    {
        return [.. Enumerable.Range(0, WindowSize).Select(index => (frame + (long)index * step) % frameCount).Distinct()];
    }
}
