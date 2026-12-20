// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;

namespace CMiX.Hap.Tests.Support;

// A mono clip of one second that holds exactly 440 periods of a sine, so it loops with no step, in a sample ring.
// A renderer reads it on a manual clock at 48 kHz into one output channel.
internal sealed class SineAudio
{
    public const int Rate = 48000;
    public const int FrameCount = Rate;
    public const int Buffer = 480;
    public const float Peak = 0.35f;

    private const int Periods = 440;

    private readonly SampleRing ring;

    private SineAudio(SampleRing ring, ManualTimeProvider time, AudioRenderer renderer)
    {
        this.ring = ring;
        Time = time;
        Renderer = renderer;
    }

    public ManualTimeProvider Time { get; }

    public AudioRenderer Renderer { get; }

    // The seconds of the manual clock.
    public double Seconds => (double)Time.GetTimestamp() / Time.TimestampFrequency;

    // The largest step between two frames of the sine.
    public static float LargestSineStep
    {
        get
        {
            var largest = 0f;
            for (var frame = 1; frame <= FrameCount; frame++)
                largest = Math.Max(largest, Math.Abs(SampleAt(frame) - SampleAt(frame - 1)));
            return largest;
        }
    }

    public static SineAudio Open()
    {
        var ring = SampleRing.ForOneSecond(1, Rate);
        var time = new ManualTimeProvider(Rate);
        var audio = new SineAudio(ring, time, new AudioRenderer(ring, Rate, FrameCount, time));
        audio.Fill();
        return audio;
    }

    // Writes every block of the clip into the ring.
    private void Fill()
    {
        var samples = new float[FrameCount];
        for (var frame = 0; frame < FrameCount; frame++)
            samples[frame] = SampleAt(frame);
        for (var block = 0; block * ring.BlockFrames < FrameCount; block++)
        {
            var first = block * ring.BlockFrames;
            var count = Math.Min(ring.BlockFrames, FrameCount - first);
            Assert.True(ring.Write(block, samples.AsSpan(first, count), count, []));
        }
    }

    // Writes a block of silence that is not of the clip into every slot of the ring, as the reader does after a seek
    // to a far place.
    public void ReplaceEveryBlock()
    {
        var silence = new float[ring.BlockSampleCount];
        var written = new long[ring.BlockCount];
        for (var slot = 0; slot < ring.BlockCount; slot++)
        {
            written[slot] = FrameCount + slot;
            Assert.True(ring.Write(written[slot], silence, ring.BlockFrames, written.AsSpan(0, slot + 1)));
        }
    }

    // The sample of a frame of the clip. A frame outside the clip loops.
    public static float SampleAt(long frame)
    {
        var place = ((frame % FrameCount) + FrameCount) % FrameCount;
        return (float)(Peak * Math.Sin(2 * Math.PI * Periods * place / FrameCount));
    }

    // Before each buffer, publish gets the seconds of the clock and publishes the target, as the main thread does.
    public float[] Read(int buffers, Action<double> publish)
    {
        var output = new float[buffers * Buffer];
        for (var buffer = 0; buffer < buffers; buffer++)
        {
            publish(Seconds);
            Renderer.Read(output.AsSpan(buffer * Buffer, Buffer), Buffer, Rate, 1);
            Time.Advance(Buffer);
        }
        return output;
    }

    public static float LargestStep(ReadOnlySpan<float> samples)
    {
        var largest = 0f;
        for (var index = 1; index < samples.Length; index++)
            largest = Math.Max(largest, Math.Abs(samples[index] - samples[index - 1]));
        return largest;
    }

    // The smallest peak of the windows of this many frames: near 0 where the output fades or stops.
    public static float SmallestPeak(ReadOnlySpan<float> samples, int window)
    {
        var smallest = float.MaxValue;
        for (var start = 0; start + window <= samples.Length; start++)
        {
            var peak = 0f;
            foreach (var sample in samples.Slice(start, window))
                peak = Math.Max(peak, Math.Abs(sample));
            smallest = Math.Min(smallest, peak);
        }
        return smallest;
    }
}
