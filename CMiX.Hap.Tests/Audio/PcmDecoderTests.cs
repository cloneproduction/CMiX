// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Buffers.Binary;
using CMiX.Hap.Audio;

namespace CMiX.Hap.Tests.Audio;

// Decodes frames built in code, as the lpcm formats that ffmpeg does not write.
public class PcmDecoderTests
{
    [Fact]
    public void Decode_Float32LittleEndian_GivesTheFloats()
    {
        var bytes = new byte[8];
        BinaryPrimitives.WriteSingleLittleEndian(bytes, 0.25f);
        BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(4), -0.75f);

        Assert.Equal([0.25f, -0.75f], Decode(Format(PcmSampleKind.Float, 32, PcmEndian.Little, 2), bytes));
    }

    [Fact]
    public void Decode_Signed24BigEndian_GivesTheValuesWithTheirSign()
    {
        byte[] bytes = [0x40, 0x00, 0x00, 0xC0, 0x00, 0x00, 0x80, 0x00, 0x00];

        Assert.Equal([0.5f, -0.5f, -1f], Decode(Format(PcmSampleKind.SignedInteger, 24, PcmEndian.Big, 3), bytes));
    }

    [Fact]
    public void Decode_Signed24LittleEndian_GivesTheValuesWithTheirSign()
    {
        byte[] bytes = [0x00, 0x00, 0x40, 0x00, 0x00, 0xC0];

        Assert.Equal([0.5f, -0.5f], Decode(Format(PcmSampleKind.SignedInteger, 24, PcmEndian.Little, 2), bytes));
    }

    [Fact]
    public void Decode_Signed16LittleEndian_GivesTheValues()
    {
        byte[] bytes = [0x00, 0x40, 0x00, 0xC0];

        Assert.Equal([0.5f, -0.5f], Decode(Format(PcmSampleKind.SignedInteger, 16, PcmEndian.Little, 2), bytes));
    }

    [Fact]
    public void Decode_EightBits_GivesSignedAndUnsignedValues()
    {
        byte[] bytes = [0x80, 0x00, 0x40];

        Assert.Equal([-1f, 0f, 0.5f], Decode(Format(PcmSampleKind.SignedInteger, 8, PcmEndian.None, 3), bytes));
        Assert.Equal([0f, -1f, -0.5f], Decode(Format(PcmSampleKind.UnsignedInteger, 8, PcmEndian.None, 3), bytes));
    }

    [Fact]
    public void Decode_G711_GivesTheValuesOfTheTables()
    {
        byte[] alaw = [0xD5, 0x55, 0xAA];
        byte[] mulaw = [0xFF, 0x80, 0x00];

        Assert.Equal([8 / 32768f, -8 / 32768f, 32256 / 32768f], Decode(Format(PcmSampleKind.ALaw, 8, PcmEndian.None, 3), alaw));
        Assert.Equal([0f, 32124 / 32768f, -32124 / 32768f], Decode(Format(PcmSampleKind.MuLaw, 8, PcmEndian.None, 3), mulaw));
    }

    [Fact]
    public void Decode_PartOfAFrame_Throws()
    {
        var format = Format(PcmSampleKind.SignedInteger, 16, PcmEndian.Little, 2);

        Assert.Throws<ArgumentException>(() => PcmDecoder.Decode(format, new byte[6], new float[3]));
    }

    [Fact]
    public void Decode_ShortSampleSpan_Throws()
    {
        var format = Format(PcmSampleKind.SignedInteger, 16, PcmEndian.Little, 2);

        Assert.Throws<ArgumentException>(() => PcmDecoder.Decode(format, new byte[8], new float[3]));
    }

    [Fact]
    public void Decode_LongSampleSpan_WritesOnlyTheSamplesOfTheFrames()
    {
        var format = Format(PcmSampleKind.SignedInteger, 16, PcmEndian.Little, 2);
        var samples = new float[] { 9, 9, 9, 9, 9 };

        var count = PcmDecoder.Decode(format, new byte[8], samples);

        Assert.Equal(4, count);
        Assert.Equal([0f, 0f, 0f, 0f, 9f], samples);
    }

    private static PcmFormat Format(PcmSampleKind kind, int bits, PcmEndian endian, int channels) =>
        new(kind, bits, endian, channels, 48000);

    private static float[] Decode(PcmFormat format, byte[] bytes)
    {
        var samples = new float[bytes.Length / format.BytesPerSample];
        PcmDecoder.Decode(format, bytes, samples);
        return samples;
    }
}
