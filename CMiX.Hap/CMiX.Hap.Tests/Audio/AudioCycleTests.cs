// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;

namespace CMiX.Hap.Tests.Audio;

public class AudioCycleTests
{
    private const long Clip = 100;

    [Theory]
    [InlineData(99, 99)]
    [InlineData(100, 0)]
    [InlineData(-1, 99)]
    [InlineData(250, 50)]
    public void ClipFrameOf_Loop_WrapsAtTheEnds(long frame, long expected)
    {
        Assert.Equal(expected, new AudioCycle(AudioEdge.Loop, Clip).ClipFrameOf(frame));
    }

    [Theory]
    [InlineData(99, 99)]
    [InlineData(100, 99)]
    [InlineData(101, 98)]
    [InlineData(199, 0)]
    [InlineData(200, 0)]
    [InlineData(-1, 0)]
    public void ClipFrameOf_PingPong_ReflectsAtTheEnds(long frame, long expected)
    {
        Assert.Equal(expected, new AudioCycle(AudioEdge.PingPong, Clip).ClipFrameOf(frame));
    }

    [Fact]
    public void PositionOf_PingPongBackward_IsOnTheSecondHalf()
    {
        var cycle = new AudioCycle(AudioEdge.PingPong, Clip);

        Assert.Equal(30, cycle.PositionOf(30, 48000));
        Assert.Equal(169, cycle.PositionOf(30, -48000));
        Assert.Equal(48000, cycle.VelocityOf(-48000));
    }

    [Theory]
    [InlineData((int)AudioEdge.Loop, 105.5, 5.5)]
    [InlineData((int)AudioEdge.Loop, -0.5, 99.5)]
    [InlineData((int)AudioEdge.PingPong, 205, 5)]
    [InlineData((int)AudioEdge.Stop, -3, -3)]
    public void Wrap_Position_PutsItIntoTheCycle(int edge, double position, double expected)
    {
        Assert.Equal(expected, new AudioCycle((AudioEdge)edge, Clip).Wrap(position), 9);
    }

    [Fact]
    public void Wrap_TinyNegativePosition_StaysBelowTheLength()
    {
        Assert.Equal(0, new AudioCycle(AudioEdge.Loop, Clip).Wrap(-1e-20));
    }
}
