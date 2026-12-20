// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;

namespace CMiX.Hap.Tests.Playback;

public class ReadAheadRulesTests
{
    private const int Forward = 1;
    private const int Backward = -1;

    [Fact]
    public void WantedFrames_LoopAtTheEnd_WrapsToTheStart()
    {
        Assert.Equal([8, 9, 0, 1], Wanted(8, Forward, 1, PlayMode.Loop, 10));
    }

    [Fact]
    public void WantedFrames_LoopBackwardAtTheStart_WrapsToTheEnd()
    {
        Assert.Equal([1, 0, 9, 8], Wanted(1, Backward, 1, PlayMode.Loop, 10));
    }

    [Fact]
    public void WantedFrames_PingPongAtTheLastFrame_TurnsBack()
    {
        Assert.Equal([9, 8, 7, 6], Wanted(9, Forward, 1, PlayMode.PingPong, 10));
    }

    [Fact]
    public void WantedFrames_PingPongBeforeTheTurn_SkipsTheFramesThatItHolds()
    {
        Assert.Equal([8, 9, 7, 6], Wanted(8, Forward, 1, PlayMode.PingPong, 10));
    }

    [Fact]
    public void WantedFrames_PingPongBackwardAtTheFirstFrame_TurnsForward()
    {
        Assert.Equal([0, 1, 2, 3], Wanted(0, Backward, 1, PlayMode.PingPong, 10));
    }

    [Theory]
    [InlineData(PlayMode.PlayOnceAndEject)]
    [InlineData(PlayMode.PlayOnceAndHold)]
    public void WantedFrames_PlayOnceAtTheEnd_Stops(PlayMode mode)
    {
        Assert.Equal([8, 9], Wanted(8, Forward, 1, mode, 10));
    }

    [Fact]
    public void WantedFrames_PlayOnceBackwardAtTheStart_Stops()
    {
        Assert.Equal([1, 0], Wanted(1, Backward, 1, PlayMode.PlayOnceAndHold, 10));
    }

    [Fact]
    public void WantedFrames_Backward_GivesTheFramesBefore()
    {
        Assert.Equal([5, 4, 3, 2], Wanted(5, Backward, 1, PlayMode.Loop, 10));
    }

    [Fact]
    public void WantedFrames_SpeedStep10_GivesFramesTenApart()
    {
        Assert.Equal([0, 10, 20, 30], Wanted(0, Forward, 10, PlayMode.Loop, 100));
    }

    [Fact]
    public void WantedFrames_SpeedStep10BackwardAtTheStart_WrapsToTheEnd()
    {
        Assert.Equal([5, 95, 85, 75], Wanted(5, Backward, 10, PlayMode.Loop, 100));
    }

    [Fact]
    public void WantedFrames_WindowLargerThanTheClip_GivesEachFrameOnce()
    {
        Assert.Equal([1, 2, 0], Wanted(1, Forward, 1, PlayMode.Loop, 3, 6));
    }

    [Fact]
    public void WantedFrames_StepOfTheClipLength_GivesTheFrameOnly()
    {
        Assert.Equal([3], Wanted(3, Forward, 10, PlayMode.Loop, 10));
    }

    [Fact]
    public void WantedFrames_NoMotion_GivesTheFrameOnly()
    {
        Assert.Equal([4], Wanted(4, 0, 1, PlayMode.Loop, 10));
    }

    [Fact]
    public void WantedFrames_NoFrame_GivesNothing()
    {
        Assert.Empty(Wanted(PlayheadPosition.NoFrame, Forward, 1, PlayMode.Loop, 10));
    }

    [Fact]
    public void WantedFrames_ClipOfOneFrameInPingPong_GivesTheFrameOnly()
    {
        Assert.Equal([0], Wanted(0, Forward, 1, PlayMode.PingPong, 1));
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
    public void BehindCountOf_Step_GivesTwoStepsAndTwoFramesUpToTheLimit(int step, int count)
    {
        Assert.Equal(count, ReadAheadRules.BehindCountOf(step));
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

    private static long[] Wanted(long frame, int direction, int step, PlayMode mode, long frameCount) =>
        Wanted(frame, direction, step, mode, frameCount, ReadAheadRules.DefaultWindowSize);

    private static long[] Wanted(long frame, int direction, int step, PlayMode mode, long frameCount, int windowSize)
    {
        var wanted = new long[windowSize];
        var count = ReadAheadRules.WantedFrames(frame, direction, step, mode, frameCount, wanted);
        return wanted[..count];
    }
}
