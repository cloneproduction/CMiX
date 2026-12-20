// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;
using CMiX.Hap.Mov;
using CMiX.Hap.Tests.Support;
using static CMiX.Hap.Tests.Support.MovBytes;

namespace CMiX.Hap.Tests.Audio;

public class PcmFormatTests
{
    private const uint LpcmFloatPacked = 0x09;
    private const uint LpcmSignedBigEndianPacked = 0x0E;
    private const uint LpcmSignedPacked = 0x0C;

    [Theory]
    [InlineData("pcm_s16le", nameof(PcmSampleKind.SignedInteger), 16, nameof(PcmEndian.Little))]
    [InlineData("pcm_s16be", nameof(PcmSampleKind.SignedInteger), 16, nameof(PcmEndian.Big))]
    [InlineData("pcm_s8", nameof(PcmSampleKind.SignedInteger), 8, nameof(PcmEndian.None))]
    [InlineData("pcm_u8", nameof(PcmSampleKind.UnsignedInteger), 8, nameof(PcmEndian.None))]
    [InlineData("pcm_s24le", nameof(PcmSampleKind.SignedInteger), 24, nameof(PcmEndian.Little))]
    [InlineData("pcm_s24be", nameof(PcmSampleKind.SignedInteger), 24, nameof(PcmEndian.Big))]
    [InlineData("pcm_s32le", nameof(PcmSampleKind.SignedInteger), 32, nameof(PcmEndian.Little))]
    [InlineData("pcm_s32be", nameof(PcmSampleKind.SignedInteger), 32, nameof(PcmEndian.Big))]
    [InlineData("pcm_f32le", nameof(PcmSampleKind.Float), 32, nameof(PcmEndian.Little))]
    [InlineData("pcm_f32be", nameof(PcmSampleKind.Float), 32, nameof(PcmEndian.Big))]
    [InlineData("pcm_f64le", nameof(PcmSampleKind.Float), 64, nameof(PcmEndian.Little))]
    [InlineData("pcm_f64be", nameof(PcmSampleKind.Float), 64, nameof(PcmEndian.Big))]
    [InlineData("pcm_alaw", nameof(PcmSampleKind.ALaw), 8, nameof(PcmEndian.None))]
    [InlineData("pcm_mulaw", nameof(PcmSampleKind.MuLaw), 8, nameof(PcmEndian.None))]
    [InlineData("hapq", nameof(PcmSampleKind.SignedInteger), 24, nameof(PcmEndian.Little))]
    [InlineData("hap", nameof(PcmSampleKind.SignedInteger), 16, nameof(PcmEndian.Little))]
    public void TryFrom_PcmFixture_GivesTheSampleFormat(string name, string kind, int bits, string endian)
    {
        var format = FormatOf(name);

        Assert.Equal(Format(kind, bits, endian, 2, 48000), format);
        Assert.Equal(2 * bits / 8, format.BytesPerFrame);
    }

    [Theory]
    [InlineData("hap-mono", 1, 48000)]
    [InlineData("hap-6ch", 6, 48000)]
    [InlineData("hap-44100", 2, 44100)]
    public void TryFrom_LayoutFixture_GivesTheChannelsAndTheRate(string name, int channels, double rate)
    {
        var format = FormatOf(name);

        Assert.Equal(new PcmFormat(PcmSampleKind.SignedInteger, 16, PcmEndian.Little, channels, rate), format);
    }

    [Fact]
    public void TryFrom_AacFixture_GivesFalse()
    {
        Assert.False(PcmFormat.TryFrom(DescriptionOf("hap-aac"), out var format));
        Assert.Null(format);
    }

    [Theory]
    [InlineData("mp4a")]
    [InlineData("ima4")]
    [InlineData("abcd")]
    public void TryFrom_TagThatIsNotPcm_GivesFalse(string tag)
    {
        var description = AudioDescription.Read(SampleEntry(tag, SoundFields(0, 2, 16, 48000)));

        Assert.False(PcmFormat.TryFrom(description, out _));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(8, true)]
    [InlineData(9, false)]
    public void TryFrom_ChannelCount_PlaysOneToEightChannels(int channels, bool plays)
    {
        var description = AudioDescription.Read(SampleEntry("sowt", SoundFields(0, channels, 16, 48000)));

        Assert.Equal(plays, PcmFormat.TryFrom(description, out _));
    }

    [Fact]
    public void TryFrom_Version1WithOtherBytesPerPacket_GivesFalse()
    {
        var entry = SampleEntry("in24", SoundFields(1, 2, 16, 48000), U32(1), U32(4), U32(8), U32(2));

        Assert.False(PcmFormat.TryFrom(AudioDescription.Read(entry), out _));
    }

    [Theory]
    [InlineData(32, LpcmFloatPacked, nameof(PcmSampleKind.Float), nameof(PcmEndian.Little))]
    [InlineData(24, LpcmSignedBigEndianPacked, nameof(PcmSampleKind.SignedInteger), nameof(PcmEndian.Big))]
    [InlineData(16, LpcmSignedPacked, nameof(PcmSampleKind.SignedInteger), nameof(PcmEndian.Little))]
    public void TryFrom_LpcmVersion2_GivesTheFormatOfTheFlags(int bits, uint flags, string kind, string endian)
    {
        var description = AudioDescription.Read(LpcmEntry(6, bits, flags, 6 * bits / 8));

        Assert.True(PcmFormat.TryFrom(description, out var format));
        Assert.Equal(Format(kind, bits, endian, 6, 96000), format);
    }

    [Theory]
    [InlineData(LpcmSignedPacked | 0x20, 12)]
    [InlineData(LpcmSignedPacked, 16)]
    [InlineData(LpcmFloatPacked, 12)]
    public void TryFrom_LpcmNotPlayable_GivesFalse(uint flags, int bytesPerPacket)
    {
        var description = AudioDescription.Read(LpcmEntry(6, 16, flags, bytesPerPacket));

        Assert.False(PcmFormat.TryFrom(description, out _));
    }

    [Fact]
    public void TryFrom_LpcmInBuiltFile_GivesSigned16LittleEndian()
    {
        var entry = SampleEntry("lpcm", SoundFields(2, 3, 16, 1), SoundFieldsVersion2(48000, 2, 16, LpcmSignedPacked, 4));
        var builder = new MovBuilder { AudioFrameCount = 100, AudioEntry = entry };

        var audio = MovReader.Read(builder.BuildStream()).Audio!;

        Assert.True(PcmFormat.TryFrom(audio.Description, out var format));
        Assert.Equal(new PcmFormat(PcmSampleKind.SignedInteger, 16, PcmEndian.Little, 2, 48000), format);
    }

    [Theory]
    [InlineData(8000, true)]
    [InlineData(384000, true)]
    [InlineData(7999, false)]
    [InlineData(384001, false)]
    [InlineData(0, false)]
    [InlineData(double.NaN, false)]
    [InlineData(double.PositiveInfinity, false)]
    public void HasPlayableSampleRate_Rate_IsTrueFrom8000To384000(double rate, bool expected)
    {
        var format = new PcmFormat(PcmSampleKind.SignedInteger, 16, PcmEndian.Little, 2, rate);

        Assert.Equal(expected, format.HasPlayableSampleRate);
    }

    // The kind and the endian come as names: a public test method cannot take an internal enum.
    private static PcmFormat Format(string kind, int bits, string endian, int channels, double rate) =>
        new(Enum.Parse<PcmSampleKind>(kind), bits, Enum.Parse<PcmEndian>(endian), channels, rate);

    private static byte[] LpcmEntry(int channels, int bits, uint flags, int bytesPerPacket) =>
        SampleEntry("lpcm", SoundFields(2, 3, 16, 1), SoundFieldsVersion2(96000, channels, bits, flags, bytesPerPacket));

    private static PcmFormat FormatOf(string name)
    {
        Assert.True(PcmFormat.TryFrom(DescriptionOf(name), out var format));
        return format;
    }

    private static AudioDescription DescriptionOf(string name)
    {
        using var file = File.OpenRead(Fixtures.ClipPath(name));
        return MovReader.Read(file).Audio!.Description;
    }
}
