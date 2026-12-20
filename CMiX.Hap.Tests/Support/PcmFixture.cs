// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;
using CMiX.Hap.Mov;

namespace CMiX.Hap.Tests.Support;

// Reads the PCM audio of a fixture clip, chunk by chunk, and decodes it into interleaved float samples.
internal sealed class PcmFixture
{
    private PcmFixture(PcmFormat format, float[] samples)
    {
        Format = format;
        Samples = samples;
    }

    public PcmFormat Format { get; }

    public float[] Samples { get; }

    public int FrameCount => Samples.Length / Format.ChannelCount;

    public float SampleAt(int frame, int channel) => Samples[frame * Format.ChannelCount + channel];

    public static PcmFixture Read(string name, int frameCount)
    {
        using var file = File.OpenRead(Fixtures.ClipPath(name));
        var audio = MovReader.Read(file).Audio!;
        if (!PcmFormat.TryFrom(audio.Description, out var format))
            throw new InvalidOperationException($"The fixture {name} has no PCM audio.");
        var samples = new float[frameCount * format.ChannelCount];
        var frame = 0;
        while (frame < frameCount)
        {
            var chunk = audio.SampleTable.ChunkOf(frame);
            var count = (int)Math.Min(frameCount - frame, chunk.FirstSample + chunk.SampleCount - frame);
            var range = format.RangeOfFrames(audio.SampleTable, frame, count);
            var bytes = new byte[range.Length];
            file.Position = range.Offset;
            file.ReadExactly(bytes);
            PcmDecoder.Decode(format, bytes, samples.AsSpan(frame * format.ChannelCount));
            frame += count;
        }
        return new PcmFixture(format, samples);
    }
}
