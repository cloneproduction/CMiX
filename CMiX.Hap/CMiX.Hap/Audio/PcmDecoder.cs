// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Buffers.Binary;

namespace CMiX.Hap.Audio;

// Turns PCM frames into float samples from -1 to 1. The samples stay interleaved, in the channel order of the file.
// One loop per sample format. No allocation.
internal static class PcmDecoder
{
    private const float Int8Scale = 1f / 128f;
    private const float Int16Scale = 1f / 32768f;
    private const float Int24Scale = 1f / 8388608f;
    private const float Int32Scale = 1f / 2147483648f;

    // Decodes whole frames into samples and gives the sample count.
    public static int Decode(PcmFormat format, ReadOnlySpan<byte> frames, Span<float> samples)
    {
        if (frames.Length % format.BytesPerFrame != 0)
            throw new ArgumentException("The bytes must hold whole frames.", nameof(frames));
        var count = frames.Length / format.BytesPerSample;
        if (samples.Length < count)
            throw new ArgumentException("The span is too short for the samples of the frames.", nameof(samples));
        var output = samples[..count];
        switch (format.Kind, format.BitsPerSample, format.Endian)
        {
            case (PcmSampleKind.SignedInteger, 8, _): DecodeSigned8(frames, output); break;
            case (PcmSampleKind.UnsignedInteger, 8, _): DecodeUnsigned8(frames, output); break;
            case (PcmSampleKind.SignedInteger, 16, PcmEndian.Little): DecodeInt16Little(frames, output); break;
            case (PcmSampleKind.SignedInteger, 16, PcmEndian.Big): DecodeInt16Big(frames, output); break;
            case (PcmSampleKind.SignedInteger, 24, PcmEndian.Little): DecodeInt24Little(frames, output); break;
            case (PcmSampleKind.SignedInteger, 24, PcmEndian.Big): DecodeInt24Big(frames, output); break;
            case (PcmSampleKind.SignedInteger, 32, PcmEndian.Little): DecodeInt32Little(frames, output); break;
            case (PcmSampleKind.SignedInteger, 32, PcmEndian.Big): DecodeInt32Big(frames, output); break;
            case (PcmSampleKind.Float, 32, PcmEndian.Little): DecodeFloat32Little(frames, output); break;
            case (PcmSampleKind.Float, 32, PcmEndian.Big): DecodeFloat32Big(frames, output); break;
            case (PcmSampleKind.Float, 64, PcmEndian.Little): DecodeFloat64Little(frames, output); break;
            case (PcmSampleKind.Float, 64, PcmEndian.Big): DecodeFloat64Big(frames, output); break;
            case (PcmSampleKind.ALaw, 8, _): DecodeALaw(frames, output); break;
            case (PcmSampleKind.MuLaw, 8, _): DecodeMuLaw(frames, output); break;
            default: throw new ArgumentException($"The PCM format {format} has no decoder.", nameof(format));
        }
        return count;
    }

    private static void DecodeSigned8(ReadOnlySpan<byte> bytes, Span<float> samples)
    {
        for (var index = 0; index < samples.Length; index++)
            samples[index] = (sbyte)bytes[index] * Int8Scale;
    }

    private static void DecodeUnsigned8(ReadOnlySpan<byte> bytes, Span<float> samples)
    {
        for (var index = 0; index < samples.Length; index++)
            samples[index] = (bytes[index] - 128) * Int8Scale;
    }

    private static void DecodeInt16Little(ReadOnlySpan<byte> bytes, Span<float> samples)
    {
        for (var index = 0; index < samples.Length; index++)
            samples[index] = BinaryPrimitives.ReadInt16LittleEndian(bytes[(index * 2)..]) * Int16Scale;
    }

    private static void DecodeInt16Big(ReadOnlySpan<byte> bytes, Span<float> samples)
    {
        for (var index = 0; index < samples.Length; index++)
            samples[index] = BinaryPrimitives.ReadInt16BigEndian(bytes[(index * 2)..]) * Int16Scale;
    }

    // The cast of the high byte to sbyte keeps the sign of the 24 bit value.
    private static void DecodeInt24Little(ReadOnlySpan<byte> bytes, Span<float> samples)
    {
        for (var index = 0; index < samples.Length; index++)
        {
            var at = index * 3;
            samples[index] = (bytes[at] | bytes[at + 1] << 8 | (sbyte)bytes[at + 2] << 16) * Int24Scale;
        }
    }

    private static void DecodeInt24Big(ReadOnlySpan<byte> bytes, Span<float> samples)
    {
        for (var index = 0; index < samples.Length; index++)
        {
            var at = index * 3;
            samples[index] = ((sbyte)bytes[at] << 16 | bytes[at + 1] << 8 | bytes[at + 2]) * Int24Scale;
        }
    }

    private static void DecodeInt32Little(ReadOnlySpan<byte> bytes, Span<float> samples)
    {
        for (var index = 0; index < samples.Length; index++)
            samples[index] = BinaryPrimitives.ReadInt32LittleEndian(bytes[(index * 4)..]) * Int32Scale;
    }

    private static void DecodeInt32Big(ReadOnlySpan<byte> bytes, Span<float> samples)
    {
        for (var index = 0; index < samples.Length; index++)
            samples[index] = BinaryPrimitives.ReadInt32BigEndian(bytes[(index * 4)..]) * Int32Scale;
    }

    private static void DecodeFloat32Little(ReadOnlySpan<byte> bytes, Span<float> samples)
    {
        for (var index = 0; index < samples.Length; index++)
            samples[index] = BinaryPrimitives.ReadSingleLittleEndian(bytes[(index * 4)..]);
    }

    private static void DecodeFloat32Big(ReadOnlySpan<byte> bytes, Span<float> samples)
    {
        for (var index = 0; index < samples.Length; index++)
            samples[index] = BinaryPrimitives.ReadSingleBigEndian(bytes[(index * 4)..]);
    }

    private static void DecodeFloat64Little(ReadOnlySpan<byte> bytes, Span<float> samples)
    {
        for (var index = 0; index < samples.Length; index++)
            samples[index] = (float)BinaryPrimitives.ReadDoubleLittleEndian(bytes[(index * 8)..]);
    }

    private static void DecodeFloat64Big(ReadOnlySpan<byte> bytes, Span<float> samples)
    {
        for (var index = 0; index < samples.Length; index++)
            samples[index] = (float)BinaryPrimitives.ReadDoubleBigEndian(bytes[(index * 8)..]);
    }

    private static void DecodeALaw(ReadOnlySpan<byte> bytes, Span<float> samples)
    {
        for (var index = 0; index < samples.Length; index++)
            samples[index] = G711Code.ALawToFloat(bytes[index]);
    }

    private static void DecodeMuLaw(ReadOnlySpan<byte> bytes, Span<float> samples)
    {
        for (var index = 0; index < samples.Length; index++)
            samples[index] = G711Code.MuLawToFloat(bytes[index]);
    }
}
