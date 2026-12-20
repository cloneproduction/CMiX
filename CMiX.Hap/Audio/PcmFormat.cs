// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;
using CMiX.Hap.Mov;

namespace CMiX.Hap.Audio;

// The sample format of a PCM audio track: the tag table of the sound description.
// The bits come from the codec tag, not from the sample size field: ffmpeg writes 16 there for in24, in32, fl32 and fl64.
// sowt, twos and raw take the bits from the sample size field, as ffmpeg does.
internal sealed record PcmFormat(
    PcmSampleKind Kind, int BitsPerSample, PcmEndian Endian, int ChannelCount, double SampleRate)
{
    public const int MaxChannelCount = 8;
    public const double MinSampleRate = 8000;
    public const double MaxSampleRate = 384000;

    private const uint LpcmFloat = 1;
    private const uint LpcmBigEndian = 2;
    private const uint LpcmSignedInteger = 4;
    private const uint LpcmNonInterleaved = 32;
    private const int EndianFlagLittle = 1;

    public int BytesPerSample => BitsPerSample / 8;

    // The bytes of one frame: one sample of each channel.
    public int BytesPerFrame => BytesPerSample * ChannelCount;

    // False for a rate that is not a number or is outside MinSampleRate to MaxSampleRate. Such a track does not play:
    // the PCM ring gets its size from the rate.
    public bool HasPlayableSampleRate => SampleRate >= MinSampleRate && SampleRate <= MaxSampleRate;

    // Gives false for a tag that is not PCM, as mp4a, and for more than MaxChannelCount channels.
    // The sample rate is not checked here: see HasPlayableSampleRate.
    public static bool TryFrom(AudioDescription description, [NotNullWhen(true)] out PcmFormat? format)
    {
        format = FormatOf(description);
        if (format is null)
            return false;
        if (format.ChannelCount < 1 || format.ChannelCount > MaxChannelCount)
            format = null;
        else if (!HasPacketSizeOfOneSample(description, format))
            format = null;
        return format is not null;
    }

    // True for a codec tag of PCM audio, also when TryFrom gives false for its channels, bits or packing.
    public static bool IsPcmTag(string codecTag)
    {
        return codecTag is "sowt" or "twos" or "raw " or "in24" or "in32" or "fl32" or "fl64" or "alaw" or "ulaw" or "lpcm";
    }

    // The bytes of frameCount frames from firstFrame. The frames must be in one chunk.
    // The offset comes from the chunk and the frame size, never from stsz: older files write the sample size 1 there.
    public ByteRange RangeOfFrames(SampleTable samples, long firstFrame, int frameCount)
    {
        var chunk = samples.ChunkOf(firstFrame);
        if (frameCount < 1 || firstFrame + frameCount > chunk.FirstSample + chunk.SampleCount)
            throw new ArgumentOutOfRangeException(nameof(frameCount), "The frames must be inside one chunk.");
        var offset = chunk.Offset + (firstFrame - chunk.FirstSample) * BytesPerFrame;
        return new ByteRange(offset, (long)frameCount * BytesPerFrame);
    }

    private static PcmFormat? FormatOf(AudioDescription description) => description.CodecTag switch
    {
        "sowt" => IntegerOf(description, PcmEndian.Little),
        "twos" => IntegerOf(description, PcmEndian.Big),
        "raw " => RawOf(description),
        "in24" => Create(description, PcmSampleKind.SignedInteger, 24, EndianOf(description)),
        "in32" => Create(description, PcmSampleKind.SignedInteger, 32, EndianOf(description)),
        "fl32" => Create(description, PcmSampleKind.Float, 32, EndianOf(description)),
        "fl64" => Create(description, PcmSampleKind.Float, 64, EndianOf(description)),
        "alaw" => Create(description, PcmSampleKind.ALaw, 8, PcmEndian.None),
        "ulaw" => Create(description, PcmSampleKind.MuLaw, 8, PcmEndian.None),
        "lpcm" => LpcmOf(description),
        _ => null,
    };

    // sowt and twos: 8 bits signed, else 16, 24 or 32 bits signed in the byte order of the tag.
    private static PcmFormat? IntegerOf(AudioDescription description, PcmEndian endian)
    {
        var bits = description.SampleSize;
        if (bits == 8)
            return Create(description, PcmSampleKind.SignedInteger, 8, PcmEndian.None);
        if (bits == 16 || bits == 24 || bits == 32)
            return Create(description, PcmSampleKind.SignedInteger, bits, endian);
        return null;
    }

    // raw: 8 bits unsigned. ffmpeg reads a sample size of 16 as 16 bits signed big endian.
    private static PcmFormat? RawOf(AudioDescription description)
    {
        if (description.SampleSize == 8)
            return Create(description, PcmSampleKind.UnsignedInteger, 8, PcmEndian.None);
        if (description.SampleSize == 16)
            return Create(description, PcmSampleKind.SignedInteger, 16, PcmEndian.Big);
        return null;
    }

    // The enda atom: 1 is little endian. No atom or 0 is big endian.
    private static PcmEndian EndianOf(AudioDescription description)
    {
        if (description.EndianFlag == EndianFlagLittle)
            return PcmEndian.Little;
        return PcmEndian.Big;
    }

    // lpcm: the bits and the format flags of the version 2 description. Only interleaved, packed frames play.
    private static PcmFormat? LpcmOf(AudioDescription description)
    {
        if (description.Version != 2)
            return null;
        var flags = description.FormatFlags;
        if ((flags & LpcmNonInterleaved) != 0)
            return null;
        var bits = description.BitsPerChannel;
        var endian = PcmEndian.Little;
        if ((flags & LpcmBigEndian) != 0)
            endian = PcmEndian.Big;
        if ((flags & LpcmFloat) != 0)
        {
            if (bits == 32 || bits == 64)
                return Create(description, PcmSampleKind.Float, bits, endian);
            return null;
        }
        if (bits == 8 && (flags & LpcmSignedInteger) != 0)
            return Create(description, PcmSampleKind.SignedInteger, 8, PcmEndian.None);
        if (bits == 8)
            return Create(description, PcmSampleKind.UnsignedInteger, 8, PcmEndian.None);
        if (bits == 16 || bits == 24 || bits == 32)
            return Create(description, PcmSampleKind.SignedInteger, bits, endian);
        return null;
    }

    private static PcmFormat Create(AudioDescription description, PcmSampleKind kind, int bits, PcmEndian endian)
    {
        if (description.Version == 2)
            return new PcmFormat(kind, bits, endian, description.Version2ChannelCount, description.Version2SampleRate);
        return new PcmFormat(kind, bits, endian, description.ChannelCount, description.SampleRate);
    }

    // Version 1 gives the bytes of one sample, version 2 the bytes of one frame. A file that disagrees does not play.
    private static bool HasPacketSizeOfOneSample(AudioDescription description, PcmFormat format)
    {
        if (description.Version == 1 && description.BytesPerPacket != 0)
            return description.BytesPerPacket == format.BytesPerSample;
        if (description.Version == 2)
            return description.FramesPerAudioPacket == 1 && description.BytesPerAudioPacket == format.BytesPerFrame;
        return true;
    }
}
