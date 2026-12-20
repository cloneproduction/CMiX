// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Audio;

// The audio engine asks for its buffers at uneven times. The clock is exact, so the speed of the audio must not move.
public class AudioRendererJitterTests
{
    private const int Rate = SineAudio.Rate;
    private const int Buffer = SineAudio.Buffer;
    private const int SettleBuffers = 1500;
    private const int Buffers = 2000;

    // Two buffers at the same time, then no buffer for two buffer times.
    [Fact]
    public void Read_BuffersAskedInPairs_KeepsTheSpeedSteady()
    {
        var audio = SineAudio.Open(0);
        var cycle = new AudioCycle(AudioEdge.Loop, SineAudio.FrameCount);
        var output = new float[Buffer];
        var slowest = double.MaxValue;
        var fastest = double.MinValue;
        for (var buffer = 0; buffer < Buffers; buffer++)
        {
            audio.Renderer.Publish(cycle, 0, cycle.Wrap(audio.Time.GetTimestamp()), Rate, 1, 0);
            var before = audio.Renderer.Position;
            audio.Renderer.Read(output, Buffer, Rate, 1);
            var speed = cycle.Wrap(audio.Renderer.Position - before) / Buffer;
            if (buffer >= SettleBuffers)
            {
                slowest = Math.Min(slowest, speed);
                fastest = Math.Max(fastest, speed);
            }
            if (buffer % 2 == 1)
                audio.Time.Advance(2 * Buffer);
        }

        Assert.InRange(slowest, 0.9998, 1);
        Assert.InRange(fastest, 1, 1.0002);
    }
}
