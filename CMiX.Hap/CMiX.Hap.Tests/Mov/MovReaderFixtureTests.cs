// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Mov;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Mov;

// Reads every ffmpeg fixture and compares the tables with the ffprobe packet table of the fixture.
// ffprobe gives one packet per video sample, one per AAC sample, and one per 1024 PCM frames.
public class MovReaderFixtureTests
{
    private const int FixtureSize = 64;

    public static TheoryData<string> Names()
    {
        var names = new TheoryData<string>();
        foreach (var path in Directory.EnumerateFiles(Fixtures.Folder(), "*.mov").Order())
            names.Add(Path.GetFileNameWithoutExtension(path));
        return names;
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void Read_Fixture_GivesTheVideoSamplesOfThePacketTable(string name)
    {
        var packets = Fixtures.ReadPackets(name);
        var video = Read(name).Video;

        var expected = packets.PacketsOf(packets.Video);
        Assert.Equal(TrackKind.Video, video.Kind);
        Assert.Equal(packets.Video.Timescale, video.Timescale);
        Assert.Equal(packets.Video.CodecTag, video.Description.CodecTag);
        Assert.Equal(FixtureSize, video.Description.Width);
        Assert.Equal(FixtureSize, video.Description.Height);
        Assert.True(video.EditList.PlaysMediaFromStart);
        Assert.Equal(expected.Count, video.SampleTable.SampleCount);
        Assert.Equal(expected.Count, video.TimeTable.SampleCount);
        for (var sample = 0; sample < expected.Count; sample++)
        {
            Assert.Equal(new ByteRange(expected[sample].Position, expected[sample].Size), video.SampleTable.RangeOf(sample));
            Assert.Equal(expected[sample].Pts, video.TimeTable.TicksOfSample(sample));
            Assert.Equal(expected[sample].Duration, video.TimeTable.DurationOfSample(sample));
        }
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void Read_Fixture_GivesTheAudioBytesOfThePacketTable(string name)
    {
        var packets = Fixtures.ReadPackets(name);
        var audio = Read(name).Audio;
        if (packets.Audio is null)
        {
            Assert.Null(audio);
            return;
        }

        Assert.NotNull(audio);
        Assert.Equal(TrackKind.Audio, audio.Kind);
        Assert.Equal(packets.Audio.Timescale, audio.Timescale);
        Assert.Equal(packets.Audio.CodecTag, audio.Description.CodecTag);
        Assert.Equal(packets.Audio.Channels, audio.Description.ChannelCount);
        Assert.Equal(packets.Audio.SampleRate, audio.Description.SampleRate);
        long ticks = 0;
        long samples = 0;
        foreach (var packet in packets.PacketsOf(packets.Audio))
        {
            var first = audio.TimeTable.SampleAtTicks(ticks);
            var count = (int)(packet.Duration / audio.TimeTable.DurationOfSample(first));
            Assert.Equal(new ByteRange(packet.Position, packet.Size), audio.SampleTable.RangeOfRun(first, count));
            ticks += packet.Duration;
            samples += count;
        }
        Assert.Equal(audio.SampleTable.SampleCount, samples);
        Assert.Equal(audio.TimeTable.TotalTicks, ticks);
    }

    [Fact]
    public void Read_AacFixture_KeepsTheAudioEditListFromMediaTime1024()
    {
        var index = Read("hap-aac");

        Assert.NotNull(index.Audio);
        var edit = Assert.Single(index.Audio.EditList.Entries);
        Assert.Equal(1024, edit.MediaTime);
        Assert.Equal(1, edit.MediaRate);
        Assert.False(index.Audio.EditList.PlaysMediaFromStart);
    }

    [Theory]
    [InlineData("pcm_s16le", 0, 16, 0, 0, null)]
    [InlineData("pcm_s24le", 1, 16, 3, 6, 1)]
    [InlineData("pcm_s24be", 1, 16, 3, 6, 0)]
    [InlineData("pcm_f64le", 1, 16, 8, 16, 1)]
    [InlineData("pcm_f64be", 1, 16, 8, 16, 0)]
    public void Read_PcmFixture_GivesTheFieldsOfTheSoundDescription(
        string name, int version, int sampleSize, int bytesPerPacket, int bytesPerFrame, int? endianFlag)
    {
        var description = Read(name).Audio!.Description;

        Assert.Equal(version, description.Version);
        Assert.Equal(sampleSize, description.SampleSize);
        Assert.Equal(bytesPerPacket, description.BytesPerPacket);
        Assert.Equal(bytesPerFrame, description.BytesPerFrame);
        Assert.Equal(endianFlag, description.EndianFlag);
    }

    private static MovIndex Read(string name)
    {
        using var file = File.OpenRead(Fixtures.ClipPath(name));
        return MovReader.Read(file);
    }
}
