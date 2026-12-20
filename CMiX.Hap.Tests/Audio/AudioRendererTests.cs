// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Audio;

// The renderer reads the whole fixture audio from the ring, on a manual clock. The first buffer holds the fade in.
// The positions start after the beep, in the sine of 440 Hz.
public class AudioRendererTests
{
    private const int Stereo = 2;
    private const int Buffer = 480;
    private const int Start = 2400;

    [Fact]
    public void Read_Speed1AtTheFileRate_GivesTheDecodedSamplesBitForBit()
    {
        var audio = AudioFixture.Open("hap", 0);
        audio.Renderer.Publish(AudioCycle.Stop,0, Start, audio.SampleRate, 1, 0);

        var output = audio.Read(4, Buffer, 48000, Stereo);

        for (var index = Buffer * Stereo; index < output.Length; index++)
            Assert.Equal(audio.Pcm.Samples[Start * Stereo + index], output[index]);
    }

    [Fact]
    public void Read_44100FileTo48000Engine_KeepsTheFrequencyAndTheLength()
    {
        var audio = AudioFixture.Open("hap-44100", 0);
        audio.Renderer.Publish(AudioCycle.Stop,0, Start, audio.SampleRate, 1, 0);

        var output = audio.Read(11, Buffer, 48000, Stereo);

        // 440 Hz crosses 0 88 times in the 100 ms after the first buffer.
        var crossings = AudioFixture.Crossings(output.AsSpan(Buffer * Stereo), Stereo, 0);
        Assert.InRange(crossings, 87, 89);
        Assert.Equal(Start + 11 * 441, audio.Renderer.Position, 6);
    }

    [Fact]
    public void Read_Speed2_DoublesTheFrequency()
    {
        var audio = AudioFixture.Open("hap", 0);
        audio.Renderer.Publish(AudioCycle.Stop,0, Start, 2 * audio.SampleRate, 1, 0);

        var output = audio.Read(11, Buffer, 48000, Stereo);

        var crossings = AudioFixture.Crossings(output.AsSpan(Buffer * Stereo), Stereo, 0);
        Assert.InRange(crossings, 175, 177);
        Assert.Equal(Start + 2 * 11 * Buffer, audio.Renderer.Position, 6);
    }

    [Fact]
    public void Read_Backward_PlaysTheSamplesInReverse()
    {
        var audio = AudioFixture.Open("hap", 0);
        const int from = 12000;
        audio.Renderer.Publish(AudioCycle.Stop,0, from, -audio.SampleRate, 1, 0);

        var output = audio.Read(4, Buffer, 48000, Stereo);

        for (var frame = Buffer; frame < 4 * Buffer; frame++)
        {
            for (var channel = 0; channel < Stereo; channel++)
                Assert.Equal(audio.Pcm.SampleAt(from - frame, channel), output[frame * Stereo + channel]);
        }
    }

    [Fact]
    public void Read_Jump_FadesWithNoLargeStep()
    {
        var audio = AudioFixture.Open("hap", 0);
        audio.Fill(1);
        audio.Renderer.Publish(AudioCycle.Stop,0, Start, audio.SampleRate, 1, 0);
        var before = audio.Read(2, Buffer, 48000, Stereo);

        audio.Renderer.Publish(AudioCycle.Stop,1, 9000.3, audio.SampleRate, 1, 0);
        var after = audio.Read(4, Buffer, 48000, Stereo);

        // A sine of 440 Hz at 0.125 moves at most 0.0072 per frame. A jump with no fade steps up to 0.25.
        var joined = before.Concat(after).ToArray();
        Assert.True(LargestStep(joined) < 0.02f, $"The largest step is {LargestStep(joined)}.");
        Assert.InRange(audio.Renderer.Position, 9000.3 + 3 * Buffer, 9000.3 + 4 * Buffer);
    }

    [Fact]
    public void Read_BlockOfAnOldGeneration_IsDropped()
    {
        var audio = AudioFixture.Open("hap", 0);
        audio.Renderer.Publish(AudioCycle.Stop,1, Start, audio.SampleRate, 1, 0);

        var silent = audio.Read(2, Buffer, 48000, Stereo);
        audio.Fill(1);
        var playing = audio.Read(2, Buffer, 48000, Stereo);

        Assert.All(silent, sample => Assert.Equal(0f, sample));
        Assert.Contains(playing, sample => Math.Abs(sample) > 0.05f);
    }

    [Fact]
    public void Read_NoMotion_GivesSilence()
    {
        var audio = AudioFixture.Open("hap", 0);
        audio.Renderer.Publish(AudioCycle.Stop,0, Start, 0, 1, 0);

        var output = audio.Read(2, Buffer, 48000, Stereo);

        Assert.All(output, sample => Assert.Equal(0f, sample));
    }

    [Fact]
    public void Read_Pause_FadesOutAndStaysSilent()
    {
        var audio = AudioFixture.Open("hap", 0);
        audio.Renderer.Publish(AudioCycle.Stop,0, Start, audio.SampleRate, 1, 0);
        var playing = audio.Read(2, Buffer, 48000, Stereo);

        audio.Renderer.Publish(AudioCycle.Stop,0, Start + 2 * Buffer, 0, 1, 0);
        var paused = audio.Read(2, Buffer, 48000, Stereo);

        Assert.True(LargestStep(playing.Concat(paused).ToArray()) < 0.02f);
        Assert.All(paused.AsSpan(Buffer * Stereo).ToArray(), sample => Assert.Equal(0f, sample));
    }

    [Fact]
    public void Read_NoTarget_GivesSilence()
    {
        var audio = AudioFixture.Open("hap", 0);
        var output = Enumerable.Repeat(1f, Buffer * Stereo).ToArray();

        audio.Renderer.Read(output, Buffer, 48000, Stereo);

        Assert.All(output, sample => Assert.Equal(0f, sample));
    }

    [Fact]
    public void Read_OutputTooShort_WritesSilenceAndThrowsNothing()
    {
        var audio = AudioFixture.Open("hap", 0);
        audio.Renderer.Publish(AudioCycle.Stop,0, Start, audio.SampleRate, 1, 0);
        var output = Enumerable.Repeat(1f, 10).ToArray();

        audio.Renderer.Read(output, Buffer, 48000, Stereo);

        Assert.All(output, sample => Assert.Equal(0f, sample));
    }

    private static float LargestStep(float[] interleaved)
    {
        var largest = 0f;
        for (var index = Stereo; index < interleaved.Length; index++)
            largest = Math.Max(largest, Math.Abs(interleaved[index] - interleaved[index - Stereo]));
        return largest;
    }
}
