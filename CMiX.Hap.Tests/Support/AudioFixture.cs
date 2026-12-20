// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;

namespace CMiX.Hap.Tests.Support;

// The whole decoded audio of a fixture clip in a sample ring, and a renderer that reads it on a manual clock.
// The fixture audio is a beep of 1760 Hz in the first 40 ms, then a sine of 440 Hz that peaks at about 0.125.
internal sealed class AudioFixture
{
    private AudioFixture(PcmFixture pcm, SampleRing ring, ManualTimeProvider time, AudioRenderer renderer)
    {
        Pcm = pcm;
        Ring = ring;
        Time = time;
        Renderer = renderer;
    }

    public PcmFixture Pcm { get; }

    public SampleRing Ring { get; }

    public ManualTimeProvider Time { get; }

    public AudioRenderer Renderer { get; }

    public double SampleRate => Pcm.Format.SampleRate;

    public static AudioFixture Open(string name, long generation)
    {
        var frameCount = (int)FixtureClip.ReadIndex(name).Audio!.SampleTable.SampleCount;
        var pcm = PcmFixture.Read(name, frameCount);
        var ring = SampleRing.ForOneSecond(pcm.Format.ChannelCount, pcm.Format.SampleRate);
        var time = new ManualTimeProvider((long)pcm.Format.SampleRate);
        var fixture = new AudioFixture(pcm, ring, time, new AudioRenderer(ring, pcm.Format.SampleRate, frameCount, time));
        fixture.Fill(generation);
        return fixture;
    }

    // Writes every block of the clip into the ring, stamped with the generation.
    public void Fill(long generation)
    {
        var channels = Pcm.Format.ChannelCount;
        var blocks = (Pcm.FrameCount + Ring.BlockFrames - 1) / Ring.BlockFrames;
        for (var block = 0; block < blocks; block++)
        {
            var first = block * Ring.BlockFrames;
            var count = Math.Min(Ring.BlockFrames, Pcm.FrameCount - first);
            var frames = Pcm.Samples.AsSpan(first * channels, count * channels);
            Assert.True(Ring.Write(block, generation, frames, count, []));
        }
    }

    // Reads buffers of frameCount frames and advances the clock by one buffer after each, at the engine rate.
    public float[] Read(int buffers, int frameCount, int engineRate, int engineChannels)
    {
        var output = new float[buffers * frameCount * engineChannels];
        for (var buffer = 0; buffer < buffers; buffer++)
        {
            var span = output.AsSpan(buffer * frameCount * engineChannels, frameCount * engineChannels);
            Renderer.Read(span, frameCount, engineRate, engineChannels);
            Time.Advance((long)Math.Round(frameCount * Time.TimestampFrequency / (double)engineRate));
        }
        return output;
    }

    // The sign changes of one channel of interleaved samples. A sample of 0 keeps the sign before it.
    public static int Crossings(ReadOnlySpan<float> samples, int channels, int channel)
    {
        var count = 0;
        var sign = 0;
        for (var index = channel; index < samples.Length; index += channels)
        {
            var next = Math.Sign(samples[index]);
            if (next == 0)
                continue;
            if (sign != 0 && next != sign)
                count++;
            sign = next;
        }
        return count;
    }
}
