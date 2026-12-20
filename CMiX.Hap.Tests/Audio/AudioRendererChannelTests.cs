// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Audio;

// The clip channels go to the engine channels: mono to every channel, the first channels in order, silence past
// the clip channels.
public class AudioRendererChannelTests
{
    private const int Buffer = 480;
    private const int Start = 2400;

    [Fact]
    public void Read_MonoClipToStereo_CopiesTheChannelToBoth()
    {
        var audio = AudioFixture.Open("hap-mono", 0);
        audio.Renderer.Publish(AudioCycle.Stop,0, Start, audio.SampleRate, 1, 0);

        var output = audio.Read(2, Buffer, 48000, 2);

        for (var frame = Buffer; frame < 2 * Buffer; frame++)
        {
            Assert.Equal(audio.Pcm.SampleAt(Start + frame, 0), output[frame * 2]);
            Assert.Equal(audio.Pcm.SampleAt(Start + frame, 0), output[frame * 2 + 1]);
        }
    }

    [Fact]
    public void Read_SixChannelClipToStereo_KeepsTheFirstTwoChannels()
    {
        var audio = AudioFixture.Open("hap-6ch", 0);
        audio.Renderer.Publish(AudioCycle.Stop,0, Start, audio.SampleRate, 1, 0);

        var output = audio.Read(2, Buffer, 48000, 2);

        for (var frame = Buffer; frame < 2 * Buffer; frame++)
        {
            Assert.Equal(audio.Pcm.SampleAt(Start + frame, 0), output[frame * 2]);
            Assert.Equal(audio.Pcm.SampleAt(Start + frame, 1), output[frame * 2 + 1]);
        }
    }

    [Fact]
    public void Read_StereoClipToFourChannels_LeavesTheLastTwoSilent()
    {
        var audio = AudioFixture.Open("hap", 0);
        audio.Renderer.Publish(AudioCycle.Stop,0, Start, audio.SampleRate, 1, 0);

        var output = audio.Read(2, Buffer, 48000, 4);

        for (var frame = Buffer; frame < 2 * Buffer; frame++)
        {
            Assert.Equal(audio.Pcm.SampleAt(Start + frame, 1), output[frame * 4 + 1]);
            Assert.Equal(0f, output[frame * 4 + 2]);
            Assert.Equal(0f, output[frame * 4 + 3]);
        }
    }

    [Fact]
    public void Read_HalfVolume_HalvesTheSamples()
    {
        var audio = AudioFixture.Open("hap", 0);
        audio.Renderer.Publish(AudioCycle.Stop,0, Start, audio.SampleRate, 0.5f, 0);

        var output = audio.Read(2, Buffer, 48000, 2);

        for (var index = Buffer * 2; index < output.Length; index++)
            Assert.Equal(audio.Pcm.Samples[Start * 2 + index] * 0.5f, output[index]);
    }

    [Fact]
    public void Read_AudioOffset_PlaysTheClockPositionOfTheOffsetBefore()
    {
        var audio = AudioFixture.Open("hap", 0);
        audio.Renderer.Publish(AudioCycle.Stop,0, Start, audio.SampleRate, 1, 0.01);

        audio.Read(1, Buffer, 48000, 2);

        Assert.Equal(Start - 480 + Buffer, audio.Renderer.Position, 6);
    }
}
