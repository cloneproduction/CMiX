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

    private static long[] Wanted(long frame, int direction, int step, PlayMode mode, long frameCount) =>
        Wanted(frame, direction, step, mode, frameCount, ReadAheadRules.DefaultWindowSize);

    private static long[] Wanted(long frame, int direction, int step, PlayMode mode, long frameCount, int windowSize)
    {
        var wanted = new long[windowSize];
        var count = ReadAheadRules.WantedFrames(frame, direction, step, mode, frameCount, wanted);
        return wanted[..count];
    }
}
