// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Audio;

// The audio track is shorter than the cycle of the clock, which has the length of the video.
// The clip is a constant signal, so a hole or a fade shows as a sample under the signal.
public class AudioRendererShortAudioTests
{
    private const int Rate = 48000;
    private const int CycleFrames = Rate;
    private const int Buffer = 480;
    private const int VideoFrame = Rate / 30;
    private const float Signal = 0.5f;
    private const int WrapIndex = 4800;
    private const int Start = CycleFrames - WrapIndex;

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(VideoFrame)]
    public void Read_LoopWithAudioShorterByAVideoFrameAtTheMost_PlaysAcrossTheWrapAtFullGain(int missing)
    {
        var output = ReadAcrossTheWrap(CycleFrames - missing);

        Assert.All(output[Buffer..], sample => Assert.Equal(Signal, sample));
    }

    [Fact]
    public void Read_LoopWithAudioShorterByMoreThanAVideoFrame_IsSilentInTheGapAndStartsAtFullGain()
    {
        const int missing = 2 * VideoFrame;

        var output = ReadAcrossTheWrap(CycleFrames - missing);

        // The four frames of the resampler mix the signal and the silence in two frames at each end of the gap.
        var gapStart = WrapIndex - missing;
        Assert.All(output[Buffer..(gapStart - 2)], sample => Assert.Equal(Signal, sample));
        Assert.All(output[(gapStart + 2)..(WrapIndex - 2)], sample => Assert.Equal(0f, sample));
        Assert.All(output[(WrapIndex + 2)..], sample => Assert.Equal(Signal, sample));
    }

    // Plays 20 buffers in Loop from WrapIndex frames before the end of the cycle. The first buffer holds the fade in.
    private static float[] ReadAcrossTheWrap(int audioFrames)
    {
        var ring = SampleRing.ForOneSecond(1, Rate);
        var time = new ManualTimeProvider(Rate);
        var renderer = new AudioRenderer(ring, Rate, audioFrames, VideoFrame, time);
        Fill(ring, audioFrames);
        var cycle = new AudioCycle(AudioEdge.Loop, CycleFrames);
        var output = new float[20 * Buffer];
        for (var buffer = 0; buffer < 20; buffer++)
        {
            renderer.Publish(cycle, 0, cycle.Wrap(Start + time.GetTimestamp()), Rate, 1, 0);
            renderer.Read(output.AsSpan(buffer * Buffer, Buffer), Buffer, Rate, 1);
            time.Advance(Buffer);
        }
        return output;
    }

    private static void Fill(SampleRing ring, int audioFrames)
    {
        var samples = new float[ring.BlockFrames];
        Array.Fill(samples, Signal);
        for (var block = 0; block * ring.BlockFrames < audioFrames; block++)
        {
            var count = Math.Min(ring.BlockFrames, audioFrames - block * ring.BlockFrames);
            Assert.True(ring.Write(block, 0, samples, count, []));
        }
    }
}
