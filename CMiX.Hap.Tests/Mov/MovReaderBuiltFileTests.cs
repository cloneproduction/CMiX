// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Mov;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Mov;

// Reads MOV files that MovBuilder makes in code: the layouts that the fixtures do not have.
public class MovReaderBuiltFileTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, true)]
    [InlineData(false, false, true)]
    public void Read_AnyLayout_GivesTheVideoSamples(bool moovFirst, bool largeAtomSizes, bool chunkOffsets64)
    {
        var builder = new MovBuilder
        {
            MoovFirst = moovFirst,
            LargeAtomSizes = largeAtomSizes,
            ChunkOffsets64 = chunkOffsets64,
        };
        var bytes = builder.Build();

        var video = MovReader.Read(new MemoryStream(bytes)).Video;

        Assert.Equal(15360, video.Timescale);
        Assert.Equal("Hap1", video.Description.CodecTag);
        Assert.Equal(64, video.Description.Width);
        Assert.Equal(4, video.SampleTable.SampleCount);
        for (var sample = 0; sample < 4; sample++)
        {
            var range = video.SampleTable.RangeOf(sample);
            Assert.Equal(builder.VideoSampleSizes[sample], range.Length);
            Assert.Equal(FirstByteOf(builder, sample), bytes[range.Offset]);
        }
    }

    [Fact]
    public void Read_AudioTrackWithAnUnknownDescriptionVersion_GivesTheVideoAndTheAudioError()
    {
        var entry = MovBytes.SampleEntry("sowt", MovBytes.SoundFields(3, 2, 16, 48000));
        var builder = new MovBuilder { AudioFrameCount = 100, AudioEntry = entry };

        var index = MovReader.Read(builder.BuildStream());

        Assert.Equal(4, index.Video.SampleTable.SampleCount);
        Assert.Null(index.Audio);
        Assert.Equal("The audio track has the unknown sound description version 3.", index.AudioError);
    }

    [Fact]
    public void Read_TwoTimeEntries_GivesTheVariableFrameTimes()
    {
        var builder = new MovBuilder { VideoTimes = [new TimeEntry(2, 512), new TimeEntry(2, 1024)] };

        var times = MovReader.Read(builder.BuildStream()).Video.TimeTable;

        Assert.Equal(2, times.Entries.Count);
        Assert.Equal(3072, times.TotalTicks);
        Assert.Equal(1024, times.TicksOfSample(2));
        Assert.Equal(3, times.SampleAtTicks(2048));
    }

    [Fact]
    public void Read_AudioTrack_GivesTheChunksOfTheAudioFrames()
    {
        var builder = new MovBuilder { AudioFrameCount = 2500, AudioFramesPerChunk = 1024 };

        var audio = MovReader.Read(builder.BuildStream()).Audio;

        Assert.NotNull(audio);
        var chunks = audio.SampleTable.Chunks().ToList();
        Assert.Equal([1024, 1024, 452], chunks.Select(chunk => chunk.SampleCount));
        Assert.Equal(chunks[0].Offset + 1024 * MovBuilder.AudioFrameSize, chunks[1].Offset);
        var range = audio.SampleTable.RangeOfRun(2048 + 100, 352);
        Assert.Equal(new ByteRange(chunks[2].Offset + 100 * MovBuilder.AudioFrameSize, 352 * MovBuilder.AudioFrameSize), range);
    }

    [Fact]
    public void RangeOfRun_RunOverTwoChunks_Throws()
    {
        var builder = new MovBuilder { AudioFrameCount = 2048, AudioFramesPerChunk = 1024 };
        var audio = MovReader.Read(builder.BuildStream()).Audio!;

        Assert.Throws<ArgumentOutOfRangeException>(() => audio.SampleTable.RangeOfRun(1000, 100));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Read_VideoEditFromMediaTime1024_ThrowsMovFormatException(int version)
    {
        var builder = new MovBuilder { VideoEdits = [new EditEntry(1000, 1024, 1)], EditListVersion = version };

        var error = Assert.Throws<MovFormatException>(() => MovReader.Read(builder.BuildStream()));

        Assert.Equal("The edit list of the video track does not play the media from time 0 at rate 1.", error.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Read_VideoEditFromMediaTime0_Plays(int version)
    {
        var builder = new MovBuilder { VideoEdits = [new EditEntry(1000, 0, 1)], EditListVersion = version };

        var edits = MovReader.Read(builder.BuildStream()).Video.EditList;

        Assert.Equal(new EditEntry(1000, 0, 1), Assert.Single(edits.Entries));
        Assert.True(edits.PlaysMediaFromStart);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Read_VideoEmptyEditThenEditFromMediaTime0_Plays(int version)
    {
        var builder = new MovBuilder
        {
            VideoEdits = [new EditEntry(507, -1, 1), new EditEntry(153600, 0, 1)],
            EditListVersion = version,
        };

        var edits = MovReader.Read(builder.BuildStream()).Video.EditList;

        Assert.Equal(-1, edits.Entries[0].MediaTime);
        Assert.True(edits.PlaysMediaFromStart);
    }

    [Fact]
    public void Read_VideoEmptyEdit_GivesItsDurationAsStartDelayAndTheMovieTimescale()
    {
        var builder = new MovBuilder { VideoEdits = [new EditEntry(507, -1, 1), new EditEntry(1000, 0, 1)] };

        var index = MovReader.Read(builder.BuildStream());

        Assert.Equal(507, index.Video.EditList.StartDelay);
        Assert.Equal(600, index.MovieTimescale);
    }

    [Theory]
    [InlineData(1024)]
    [InlineData(-1)]
    public void Read_VideoEmptyEditThenAnotherEdit_ThrowsMovFormatException(long mediaTime)
    {
        var builder = new MovBuilder { VideoEdits = [new EditEntry(507, -1, 1), new EditEntry(1000, mediaTime, 1)] };

        Assert.Throws<MovFormatException>(() => MovReader.Read(builder.BuildStream()));
    }

    [Fact]
    public void Read_VideoEmptyEditOnly_ThrowsMovFormatException()
    {
        var builder = new MovBuilder { VideoEdits = [new EditEntry(507, -1, 1)] };

        Assert.Throws<MovFormatException>(() => MovReader.Read(builder.BuildStream()));
    }

    [Fact]
    public void Read_AudioEditFromMediaTime1024_KeepsTheEditList()
    {
        var builder = new MovBuilder { AudioFrameCount = 2048, AudioEdits = [new EditEntry(1000, 1024, 1)] };

        var audio = MovReader.Read(builder.BuildStream()).Audio;

        Assert.NotNull(audio);
        Assert.Equal(1024, Assert.Single(audio.EditList.Entries).MediaTime);
        Assert.False(audio.EditList.PlaysMediaFromStart);
    }

    [Fact]
    public void Read_NoVideoTrack_ThrowsMovFormatException()
    {
        var builder = new MovBuilder { HasVideo = false, AudioFrameCount = 1024 };

        var error = Assert.Throws<MovFormatException>(() => MovReader.Read(builder.BuildStream()));

        Assert.Equal("The file has no video track.", error.Message);
    }

    [Fact]
    public void Read_EmptyFile_ThrowsMovFormatException()
    {
        var error = Assert.Throws<MovFormatException>(() => MovReader.Read(new MemoryStream()));

        Assert.Equal("The file has no moov atom.", error.Message);
    }

    [Fact]
    public void Read_TruncatedMoov_ThrowsMovFormatException()
    {
        var bytes = new MovBuilder().Build();

        var error = Assert.Throws<MovFormatException>(() => MovReader.Read(new MemoryStream(bytes[..^10])));

        Assert.Contains("The atom moov at byte", error.Message);
        Assert.EndsWith("ends past the end of its parent.", error.Message);
    }

    [Fact]
    public void Read_TruncatedSampleData_ThrowsMovFormatException()
    {
        var bytes = new MovBuilder { MoovFirst = true }.Build();
        var truncated = new MemoryStream(bytes[..^10]);

        var error = Assert.Throws<MovFormatException>(() => MovReader.Read(truncated));

        Assert.Equal("The sample 3 ends past the end of the file.", error.Message);
    }

    [Fact]
    public void Read_AtomSizePastItsParent_ThrowsMovFormatException()
    {
        var builder = new MovBuilder { OversizedAtom = "stsz" };

        var error = Assert.Throws<MovFormatException>(() => MovReader.Read(builder.BuildStream()));

        Assert.Contains("The atom stsz at byte", error.Message);
        Assert.EndsWith("ends past the end of its parent.", error.Message);
    }

    [Fact]
    public void Read_FewerTimesThanSamples_ThrowsMovFormatException()
    {
        var builder = new MovBuilder { VideoTimes = [new TimeEntry(3, 512)] };

        var error = Assert.Throws<MovFormatException>(() => MovReader.Read(builder.BuildStream()));

        Assert.Equal("The stts and stsz atoms of the video track have a different sample count.", error.Message);
    }

    private static byte FirstByteOf(MovBuilder builder, int sample) =>
        (byte)(builder.VideoSampleSizes.Take(sample).Sum() % 251);
}
