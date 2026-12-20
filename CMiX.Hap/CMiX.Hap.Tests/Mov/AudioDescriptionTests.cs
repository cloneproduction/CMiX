// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Mov;
using static CMiX.Hap.Tests.Support.MovBytes;

namespace CMiX.Hap.Tests.Mov;

public class AudioDescriptionTests
{
    [Fact]
    public void Read_Version2Entry_GivesTheVersion2Fields()
    {
        var entry = SampleEntry(
            "lpcm", SoundFields(2, 3, 16, 1), SoundFieldsVersion2(96000, 6, 24, 0x0C, 18));

        var description = AudioDescription.Read(entry);

        Assert.Equal("lpcm", description.CodecTag);
        Assert.Equal(2, description.Version);
        Assert.Equal(96000, description.Version2SampleRate);
        Assert.Equal(6, description.Version2ChannelCount);
        Assert.Equal(24, description.BitsPerChannel);
        Assert.Equal(0x0Cu, description.FormatFlags);
        Assert.Equal(18, description.BytesPerAudioPacket);
        Assert.Equal(1, description.FramesPerAudioPacket);
        Assert.Null(description.EndianFlag);
    }

    [Fact]
    public void Read_Version1EntryWithWave_GivesTheEndianFlag()
    {
        var wave = Atom("wave", Atom("frma", Code("in32")), Atom("enda", U16(1)), Zeros(8));
        var entry = SampleEntry(
            "in32", SoundFields(1, 2, 16, 48000), U32(1), U32(4), U32(8), U32(2), wave);

        var description = AudioDescription.Read(entry);

        Assert.Equal(1, description.Version);
        Assert.Equal(2, description.ChannelCount);
        Assert.Equal(48000, description.SampleRate);
        Assert.Equal(1, description.SamplesPerPacket);
        Assert.Equal(4, description.BytesPerPacket);
        Assert.Equal(8, description.BytesPerFrame);
        Assert.Equal(2, description.BytesPerSample);
        Assert.Equal(1, description.EndianFlag);
    }

    [Fact]
    public void Read_UnknownVersion_ThrowsMovFormatException()
    {
        var entry = SampleEntry("sowt", SoundFields(3, 2, 16, 48000));

        var error = Assert.Throws<MovFormatException>(() => AudioDescription.Read(entry));

        Assert.Equal("The audio track has the unknown sound description version 3.", error.Message);
    }
}
