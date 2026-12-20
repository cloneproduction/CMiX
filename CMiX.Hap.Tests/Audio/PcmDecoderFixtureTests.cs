// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Audio;

// Decodes the audio of the fixtures. Every fixture holds the same signal: a beep of 1760 Hz in the first 40 ms,
// then a sine of 440 Hz. Channel n has the gain 1/(n+1). pcm_f64le is the reference.
public class PcmDecoderFixtureTests
{
    private const string Reference = "pcm_f64le";

    [Theory]
    [InlineData("pcm_s16le", 1e-4)]
    [InlineData("pcm_s16be", 1e-4)]
    [InlineData("pcm_s8", 1e-2)]
    [InlineData("pcm_u8", 1e-2)]
    [InlineData("pcm_s24le", 1e-6)]
    [InlineData("pcm_s24be", 1e-6)]
    [InlineData("pcm_s32le", 1e-6)]
    [InlineData("pcm_s32be", 1e-6)]
    [InlineData("pcm_f32le", 1e-6)]
    [InlineData("pcm_f32be", 1e-6)]
    [InlineData("pcm_f64be", 0)]
    [InlineData("pcm_alaw", 8e-3)]
    [InlineData("pcm_mulaw", 8e-3)]
    public void Decode_PcmFixture_GivesTheSignalOfTheReference(string name, double tolerance)
    {
        var frames = BeepFrames(48000) * 2;
        var expected = PcmFixture.Read(Reference, frames).Samples;

        var actual = PcmFixture.Read(name, frames).Samples;

        Assert.Equal(expected.Length, actual.Length);
        for (var index = 0; index < expected.Length; index++)
            Assert.True(Math.Abs(expected[index] - actual[index]) <= tolerance, $"Sample {index}: {expected[index]} and {actual[index]}");
    }

    [Theory]
    [InlineData("pcm_f64le")]
    [InlineData("hap-mono")]
    [InlineData("hap-44100")]
    [InlineData("hap-6ch")]
    public void Decode_Fixture_StartsWithTheBeepAtFrame0(string name)
    {
        var rate = (int)PcmFixture.Read(name, 1).Format.SampleRate;
        var beep = BeepFrames(rate);
        var audio = PcmFixture.Read(name, beep * 2);

        var beepCrossings = Crossings(audio, 0, beep);
        var sineCrossings = Crossings(audio, beep, beep);

        // 1760 Hz crosses 0 about 141 times in 40 ms, 440 Hz about 35 times.
        Assert.InRange(beepCrossings, 135, 147);
        Assert.InRange(sineCrossings, 32, 38);
    }

    [Theory]
    [InlineData("pcm_f64le")]
    [InlineData("hap")]
    [InlineData("hap-6ch")]
    public void Decode_Fixture_GivesChannelNTheGainOfOneOverNPlusOne(string name)
    {
        var audio = PcmFixture.Read(name, 4800);
        var reference = Rms(audio, 0);

        for (var channel = 1; channel < audio.Format.ChannelCount; channel++)
            Assert.Equal(1.0 / (channel + 1), Rms(audio, channel) / reference, 3);
    }

    [Theory]
    [InlineData("hap-mono", 1, 48000)]
    [InlineData("hap-44100", 2, 44100)]
    public void Decode_LayoutFixture_GivesEveryFrame(string name, int channels, int rate)
    {
        var frames = rate / 3;

        var audio = PcmFixture.Read(name, frames);

        Assert.Equal(channels, audio.Format.ChannelCount);
        Assert.Equal(frames, audio.FrameCount);
        Assert.InRange(audio.Samples.Max(), 0.1f, 1f);
    }

    // The beep of the ffmpeg sine source lasts one 25th of a second.
    private static int BeepFrames(int rate) => rate / 25;

    private static int Crossings(PcmFixture audio, int firstFrame, int frameCount)
    {
        var count = 0;
        for (var frame = firstFrame + 1; frame < firstFrame + frameCount; frame++)
        {
            if (Math.Sign(audio.SampleAt(frame - 1, 0)) != Math.Sign(audio.SampleAt(frame, 0)))
                count++;
        }
        return count;
    }

    private static double Rms(PcmFixture audio, int channel)
    {
        var sum = 0.0;
        for (var frame = 0; frame < audio.FrameCount; frame++)
            sum += audio.SampleAt(frame, channel) * (double)audio.SampleAt(frame, channel);
        return Math.Sqrt(sum / audio.FrameCount);
    }
}
