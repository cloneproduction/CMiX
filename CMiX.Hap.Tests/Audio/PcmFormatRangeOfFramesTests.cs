// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;
using CMiX.Hap.Mov;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Audio;

public class PcmFormatRangeOfFramesTests
{
    [Theory]
    [InlineData("pcm_s16le")]
    [InlineData("pcm_s24be")]
    [InlineData("pcm_f64le")]
    [InlineData("hap-6ch")]
    public void RangeOfFrames_Fixture_EqualsTheRangeOfTheSampleTable(string name)
    {
        using var file = File.OpenRead(Fixtures.ClipPath(name));
        var audio = MovReader.Read(file).Audio!;
        Assert.True(PcmFormat.TryFrom(audio.Description, out var format));
        var chunk = audio.SampleTable.ChunkOf(0);

        var range = format.RangeOfFrames(audio.SampleTable, 10, chunk.SampleCount - 10);

        Assert.Equal(format.BytesPerFrame, audio.SampleTable.FixedSampleSize);
        Assert.Equal(audio.SampleTable.RangeOfRun(10, chunk.SampleCount - 10), range);
    }

    [Fact]
    public void RangeOfFrames_SampleSizeOne_UsesTheChunkOffsetAndTheFrameSize()
    {
        var builder = new MovBuilder { AudioFrameCount = 2500, AudioFramesPerChunk = 1024, AudioSampleSize = 1 };
        var audio = MovReader.Read(builder.BuildStream()).Audio!;
        Assert.True(PcmFormat.TryFrom(audio.Description, out var format));
        var chunk = audio.SampleTable.ChunkOf(2048);

        var range = format.RangeOfFrames(audio.SampleTable, 2048 + 100, 352);

        Assert.Equal(1, audio.SampleTable.FixedSampleSize);
        Assert.Equal(new ByteRange(chunk.Offset + 100 * MovBuilder.AudioFrameSize, 352 * MovBuilder.AudioFrameSize), range);
    }

    [Theory]
    [InlineData(1000, 100)]
    [InlineData(0, 0)]
    public void RangeOfFrames_RunOutsideOneChunk_Throws(long firstFrame, int frameCount)
    {
        var builder = new MovBuilder { AudioFrameCount = 2048, AudioFramesPerChunk = 1024 };
        var audio = MovReader.Read(builder.BuildStream()).Audio!;
        Assert.True(PcmFormat.TryFrom(audio.Description, out var format));

        Assert.Throws<ArgumentOutOfRangeException>(() => format.RangeOfFrames(audio.SampleTable, firstFrame, frameCount));
    }
}
