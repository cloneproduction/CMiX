// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Tests.Support;

public class FixturesTests
{
    private static string[] NamesWithAudio() =>
    [
        "hap", "hap-nosnappy", "hapq", "hapq-chunks4", "hap-mono", "hap-6ch", "hap-44100", "hap-aac",
        "pcm_s16le", "pcm_s16be", "pcm_s8", "pcm_u8", "pcm_s24le", "pcm_s24be", "pcm_s32le", "pcm_s32be",
        "pcm_f32le", "pcm_f32be", "pcm_f64le", "pcm_f64be", "pcm_alaw", "pcm_mulaw",
    ];

    private static string[] NamesWithoutAudio() => ["hap-alpha", "hap-noaudio"];

    public static TheoryData<string> ClipsWithAudio() => new(NamesWithAudio());

    public static TheoryData<string> ClipsWithoutAudio() => new(NamesWithoutAudio());

    public static TheoryData<string> AllClips() => new([.. NamesWithAudio(), .. NamesWithoutAudio()]);

    [Theory]
    [MemberData(nameof(AllClips))]
    public void ClipPath_EveryFixture_PointsToAClipAndItsTable(string name)
    {
        Assert.True(File.Exists(Fixtures.ClipPath(name)), Fixtures.ClipPath(name));
        Assert.True(File.Exists(Fixtures.PacketTablePath(name)), Fixtures.PacketTablePath(name));
    }

    [Theory]
    [MemberData(nameof(AllClips))]
    public void ReadPackets_EveryFixture_GivesTenVideoPacketsInsideTheClip(string name)
    {
        var table = Fixtures.ReadPackets(name);
        var clipLength = new FileInfo(Fixtures.ClipPath(name)).Length;

        var video = table.PacketsOf(table.Video);

        Assert.Equal(10, video.Count);
        Assert.Equal(15360, table.Video.Timescale);
        Assert.All(table.Packets, packet => Assert.InRange(packet.Position + packet.Size, 1, clipLength));
    }

    [Theory]
    [MemberData(nameof(ClipsWithAudio))]
    public void ReadPackets_ClipWithAudio_GivesAudioPackets(string name)
    {
        var table = Fixtures.ReadPackets(name);

        Assert.NotNull(table.Audio);
        Assert.NotEmpty(table.PacketsOf(table.Audio));
        Assert.True(table.Audio.SampleRate > 0);
        Assert.True(table.Audio.Channels > 0);
    }

    [Theory]
    [MemberData(nameof(ClipsWithoutAudio))]
    public void ReadPackets_ClipWithoutAudio_GivesNoAudioStream(string name)
    {
        Assert.Null(Fixtures.ReadPackets(name).Audio);
    }

    [Fact]
    public void ReadPackets_RawTag_KeepsTheTrailingSpace()
    {
        Assert.Equal("raw ", Fixtures.ReadPackets("pcm_u8").Audio!.CodecTag);
    }
}
