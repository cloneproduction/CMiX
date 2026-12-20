// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;

namespace CMiX.Hap.Tests.Playback;

public class ReadAheadRulesTests
{
    private const int Forward = 1;
    private const int Backward = -1;

    [Theory]
    [InlineData(0, 60, 0)]
    [InlineData(1, 60, 1 / 120.0)]
    [InlineData(4, 50, 0.04)]
    [InlineData(2, 0, 1 / 60.0)]
    [InlineData(2, double.NaN, 1 / 60.0)]
    public void SampleTimeOf_SampleAndEngineRate_GivesHalfAnUpdatePerSample(int sample, double engineRate, double seconds)
    {
        Assert.Equal(seconds, ReadAheadRules.SampleTimeOf(sample, engineRate), 12);
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(8, 8, true)]
    [InlineData(5, 9, false)]
    [InlineData(9, 3, true)]
    [InlineData(9, 4, false)]
    [InlineData(63, 1, true)]
    [InlineData(64, 1, false)]
    public void NeedsSample_SampleAndFrameCount_SamplesTheUpdatesAheadAndFourFramesAtLeast(int sample, int frameCount, bool needed)
    {
        Assert.Equal(needed, ReadAheadRules.NeedsSample(sample, frameCount));
    }

    [Fact]
    public void FramesBehind_Forward_GivesTheFrameThenTheFramesBefore()
    {
        Assert.Equal([5, 4, 3, 2], Behind(5, Forward, PlayMode.PingPong, 10, 4));
    }

    [Fact]
    public void FramesBehind_LoopAtTheStart_WrapsToTheEnd()
    {
        Assert.Equal([1, 0, 9, 8], Behind(1, Forward, PlayMode.Loop, 10, 4));
    }

    [Fact]
    public void FramesBehind_LoopBackwardAtTheEnd_WrapsToTheStart()
    {
        Assert.Equal([8, 9, 0, 1], Behind(8, Backward, PlayMode.Loop, 10, 4));
    }

    [Theory]
    [InlineData(PlayMode.PingPong)]
    [InlineData(PlayMode.PlayOnceAndHold)]
    public void FramesBehind_NotLoopAtTheStart_Stops(PlayMode mode)
    {
        Assert.Equal([1, 0], Behind(1, Forward, mode, 10, 4));
    }

    [Fact]
    public void FramesBehind_NoMotion_GivesTheFrameOnly()
    {
        Assert.Equal([4], Behind(4, 0, PlayMode.Loop, 10, 4));
    }

    [Fact]
    public void FramesBehind_LongerThanTheClip_GivesEachFrameOnce()
    {
        Assert.Equal([1, 0, 2], Behind(1, Forward, PlayMode.Loop, 3, 6));
    }

    [Theory]
    [InlineData(1, 4)]
    [InlineData(5, 12)]
    [InlineData(1000, 256)]
    public void BehindCountOf_Step_GivesTwoStepsAndTwoFramesUpToTheLimitThenTheLateFrames(int step, int count)
    {
        Assert.Equal(count + ReadAheadRules.LateFrames, ReadAheadRules.BehindCountOf(step));
    }

    [Theory]
    [InlineData(1, 30, 60, 1)]
    [InlineData(1, 60, 60, 1)]
    [InlineData(10, 30, 60, 5)]
    [InlineData(4, 60, 60, 4)]
    [InlineData(2.6, 25, 60, 1)]
    [InlineData(0, 30, 60, 1)]
    [InlineData(1, 30, 0, 1)]
    public void StepOf_SpeedAndRates_GivesTheRoundedStepOfAtLeastOne(double speed, double clipRate, double engineRate, int step)
    {
        Assert.Equal(step, ReadAheadRules.StepOf(speed, clipRate, engineRate));
    }

    private static long[] Behind(long frame, int direction, PlayMode mode, long frameCount, int length)
    {
        var behind = new long[length];
        var count = ReadAheadRules.FramesBehind(frame, direction, mode, frameCount, behind);
        return behind[..count];
    }
}
