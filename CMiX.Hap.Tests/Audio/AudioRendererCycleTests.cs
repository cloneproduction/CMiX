// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Audio;

// The renderer folds its position on the cycle of the play mode. The clip is a sine that loops with no step.
// The first buffer holds the fade in. The clock publishes the folded clip position before each buffer.
public class AudioRendererCycleTests
{
    private const int ClipFrames = SineAudio.FrameCount;
    private const int Rate = SineAudio.Rate;
    private const int Buffer = SineAudio.Buffer;
    private const int VideoFrame = Rate / 30;

    private static readonly AudioCycle Loop = new(AudioEdge.Loop, ClipFrames);
    private static readonly AudioCycle PingPong = new(AudioEdge.PingPong, ClipFrames);

    [Fact]
    public void Read_LoopWrapAtSpeed1_PlaysTheSineAcrossTheWrapAtFullGain()
    {
        AssertLoopPlays(ClipFrames - 2400, Rate);
    }

    [Fact]
    public void Read_LoopWrapBackward_PlaysTheSineAcrossTheWrapAtFullGain()
    {
        AssertLoopPlays(2400, -Rate);
    }

    [Fact]
    public void Read_LoopWrapAtSpeed2_PlaysTheSineAcrossTheWrapAtFullGain()
    {
        AssertLoopPlays(ClipFrames - 4800, 2 * Rate);
    }

    [Fact]
    public void Read_PingPongTurn_ReflectsWithNoGapAndNoFade()
    {
        var audio = SineAudio.Open(0);
        const int start = ClipFrames - 2400;

        var output = audio.Read(10, seconds => PublishPingPong(audio, start + seconds * Rate, 0));

        for (var index = Buffer; index < output.Length; index++)
        {
            var place = start + index;
            var clipFrame = place;
            if (place >= ClipFrames)
                clipFrame = 2 * ClipFrames - 1 - place;
            Assert.Equal(SineAudio.SampleAt(clipFrame), output[index], 6);
        }
    }

    [Fact]
    public void Read_PingPongTurnWithTheSkippedVideoFrame_KeepsTheGainAndCorrectsTheDrift()
    {
        var audio = SineAudio.Open(0);
        const int start = ClipFrames - 2400;

        var output = audio.Read(20, seconds => PublishPingPong(audio, start + seconds * Rate, VideoFrame));

        var played = output.AsSpan(Buffer);
        Assert.True(SineAudio.LargestStep(played) < SineAudio.LargestSineStep * 1.01f);
        Assert.True(SineAudio.SmallestPeak(played, 120) > 0.9f * SineAudio.Peak);
    }

    [Fact]
    public void Read_StopAtTheEnd_FadesOutAndStaysSilent()
    {
        var audio = SineAudio.Open(0);
        const int start = ClipFrames - 2400;
        var cycle = new AudioCycle(AudioEdge.Stop, ClipFrames);

        var output = audio.Read(10, seconds =>
        {
            var position = start + seconds * Rate;
            var velocity = (double)Rate;
            if (position >= ClipFrames - 1)
            {
                position = ClipFrames - 1;
                velocity = 0;
            }
            audio.Renderer.Publish(cycle, 0, position, velocity, 1, 0);
        });

        Assert.True(SineAudio.LargestStep(output) < SineAudio.LargestSineStep * 1.1f);
        Assert.Equal(SineAudio.SampleAt(start + Buffer), output[Buffer], 6);
        Assert.All(output.AsSpan(2400).ToArray(), sample => Assert.Equal(0f, sample));
    }

    [Fact]
    public void Read_SeekInLoop_FadesOutAndIn()
    {
        var audio = SineAudio.Open(0);
        audio.Read(3, seconds => audio.Renderer.Publish(Loop, 0, 1000 + seconds * Rate, Rate, 1, 0));
        audio.Fill(1);

        var seek = audio.Read(4, seconds => audio.Renderer.Publish(Loop, 1, 30000.3 + seconds * Rate, Rate, 1, 0));

        // A fade of the gain moves a sample by at most Peak / 240 more than the sine.
        Assert.True(SineAudio.SmallestPeak(seek, 24) < 0.02f);
        Assert.True(SineAudio.LargestStep(seek) < SineAudio.LargestSineStep + SineAudio.Peak / 200);
    }

    // The fade out of the seek starts 100 frames before the edge of ring block 5 and goes into that block.
    // The reader wrote every block of the new generation before the fade, so the ring lost the old blocks.
    [Fact]
    public void Read_SeekBeforeABlockEdgeAfterTheRingLostTheOldBlocks_FadesOutWithNoStep()
    {
        var audio = SineAudio.Open(0);
        const int start = 5 * 1024 - 2 * Buffer - 100;
        audio.Read(2, seconds => audio.Renderer.Publish(Loop, 0, start + seconds * Rate, Rate, 1, 0));
        audio.Fill(1);

        var seek = audio.Read(1, seconds => audio.Renderer.Publish(Loop, 1, 30000.3 + seconds * Rate, Rate, 1, 0));

        Assert.True(SineAudio.LargestStep(seek) < SineAudio.LargestSineStep + SineAudio.Peak / 200);
    }

    private static void AssertLoopPlays(int start, double velocity)
    {
        var audio = SineAudio.Open(0);
        var speed = (int)(velocity / Rate);

        var output = audio.Read(10, seconds => audio.Renderer.Publish(Loop, 0, Loop.Wrap(start + seconds * velocity), velocity, 1, 0));

        for (var index = Buffer; index < output.Length; index++)
            Assert.Equal(SineAudio.SampleAt(start + speed * index), output[index], 6);
        Assert.True(SineAudio.LargestStep(output.AsSpan(Buffer)) <= Math.Abs(speed) * SineAudio.LargestSineStep * 1.01f);
    }

    // The clock reflects at the edges. After the turn at the end it is skip frames ahead, as the video skips a frame.
    private static void PublishPingPong(SineAudio audio, double place, int skip)
    {
        var turn = place % (2 * ClipFrames);
        if (turn < ClipFrames)
        {
            audio.Renderer.Publish(PingPong, 0, turn, Rate, 1, 0);
            return;
        }
        audio.Renderer.Publish(PingPong, 0, 2 * ClipFrames - 1 - turn - skip, -Rate, 1, 0);
    }
}
