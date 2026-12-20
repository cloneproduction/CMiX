// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Codec;

// Decodes one HAP sample into the BC blocks of its planes, at the plane offsets of the layout.
// A bad sample gives false and the error. The decoder writes only inside the planes of the layout.
internal static class HapDecoder
{
    // The largest count of threads that decode the chunks of a section. -1 is no limit, as ParallelOptions has it.
    private const int OneThread = 1;
    private const int EveryThread = -1;

    // Decodes the chunks of a chunked section on this thread.
    public static bool TryDecode(ReadOnlyMemory<byte> sample, HapFrameLayout layout, Memory<byte> output, out HapDecodeError error)
    {
        error = Decode(sample, layout, output, OneThread);
        return error == HapDecodeError.None;
    }

    // Decodes the chunks of a chunked section on pool threads, and waits for all of them.
    // The result and the error are the same as the result and the error of TryDecode.
    public static bool TryDecodeParallel(ReadOnlyMemory<byte> sample, HapFrameLayout layout, Memory<byte> output, out HapDecodeError error)
    {
        error = Decode(sample, layout, output, EveryThread);
        return error == HapDecodeError.None;
    }

    // Reads the texture code of the first texture section of a sample, also inside a section of multiple images.
    // The codec tag of Hap HDR does not tell signed from unsigned BC6H: the texture code of a frame tells it.
    public static bool TryReadTextureCode(ReadOnlySpan<byte> sample, out byte textureCode)
    {
        textureCode = 0;
        if (!HapSection.TryRead(sample, 0, out var section))
            return false;
        if (section.Type != HapSectionType.MultipleImages)
            return TryTextureCodeOf(section, out textureCode);
        var position = section.BodyOffset;
        while (position < section.End)
        {
            if (!HapSection.TryRead(sample[..section.End], position, out var image))
                return false;
            if (TryTextureCodeOf(image, out textureCode))
                return true;
            position = image.End;
        }
        return false;
    }

    private static bool TryTextureCodeOf(HapSection section, out byte textureCode)
    {
        textureCode = HapSectionType.TextureCode(section.Type);
        return HapSectionType.IsTexture(section.Type);
    }

    private static HapDecodeError Decode(ReadOnlyMemory<byte> sample, HapFrameLayout layout, Memory<byte> output, int threads)
    {
        if (output.Length < layout.TotalByteCount)
            return HapDecodeError.OutputTooSmall;
        if (!HapSection.TryRead(sample.Span, 0, out var section))
            return HapDecodeError.Truncated;
        if (section.Type == HapSectionType.MultipleImages)
            return DecodeImages(sample[..section.End], section, layout, output, threads);
        if (!HapSectionType.IsTexture(section.Type))
            return HapDecodeError.UnknownSectionType;
        if (layout.PlaneCount != 1)
            return HapDecodeError.MissingPlane;
        return DecodePlane(sample, section, layout, 0, output, threads);
    }

    // The images of the section come in any order. Each one goes to the plane of its texture type.
    // A section of an unknown type is skipped, as the HAP draft asks.
    private static HapDecodeError DecodeImages(ReadOnlyMemory<byte> sample, HapSection section, HapFrameLayout layout, Memory<byte> output, int threads)
    {
        var decodedPlanes = 0;
        var position = section.BodyOffset;
        while (position < section.End)
        {
            if (!HapSection.TryRead(sample.Span, position, out var image))
                return HapDecodeError.Truncated;
            position = image.End;
            if (!HapSectionType.IsTexture(image.Type))
                continue;
            var plane = layout.PlaneIndexOf(HapSectionType.TextureCode(image.Type));
            if (plane < 0 || (decodedPlanes & (1 << plane)) != 0)
                return HapDecodeError.WrongTextureType;
            var error = DecodePlane(sample, image, layout, plane, output, threads);
            if (error != HapDecodeError.None)
                return error;
            decodedPlanes |= 1 << plane;
        }
        if (decodedPlanes != (1 << layout.PlaneCount) - 1)
            return HapDecodeError.MissingPlane;
        return HapDecodeError.None;
    }

    private static HapDecodeError DecodePlane(ReadOnlyMemory<byte> sample, HapSection section, HapFrameLayout layout, int plane, Memory<byte> output, int threads)
    {
        if (HapSectionType.TextureCode(section.Type) != layout.PlaneTextureCode(plane))
            return HapDecodeError.WrongTextureType;
        var target = output.Slice(layout.PlaneOffset(plane), layout.PlaneByteCount(plane));
        var compressor = HapSectionType.Compressor(section.Type);
        if (compressor == HapSectionType.CompressorNone)
            return Copy(section.BodyOf(sample.Span), target.Span);
        if (compressor == HapSectionType.CompressorSnappy)
            return DecodeSnappy(section.BodyOf(sample.Span), target.Span);
        if (compressor == HapSectionType.CompressorChunked)
            return DecodeChunked(sample, section, target, threads);
        return HapDecodeError.UnknownSectionType;
    }

    private static HapDecodeError Copy(ReadOnlySpan<byte> body, Span<byte> target)
    {
        if (body.Length != target.Length)
            return HapDecodeError.WrongPlaneSize;
        body.CopyTo(target);
        return HapDecodeError.None;
    }

    private static HapDecodeError DecodeSnappy(ReadOnlySpan<byte> body, Span<byte> target)
    {
        if (!SnappyBlock.TryGetLength(body, out var length))
            return HapDecodeError.BadSnappyData;
        if (length != target.Length)
            return HapDecodeError.WrongPlaneSize;
        if (!SnappyBlock.TryDecompressExactly(body, target))
            return HapDecodeError.BadSnappyData;
        return HapDecodeError.None;
    }

    private static HapDecodeError DecodeChunked(ReadOnlyMemory<byte> sample, HapSection section, Memory<byte> target, int threads)
    {
        if (!HapChunkTable.TryRead(sample.Span, section, out var table))
            return HapDecodeError.BadChunkTable;
        if (table.OutputSize != target.Length)
            return HapDecodeError.WrongPlaneSize;
        var options = new ParallelOptions { MaxDegreeOfParallelism = threads };
        if (!table.TryDecodeChunks(sample, target, options))
            return HapDecodeError.BadSnappyData;
        return HapDecodeError.None;
    }
}
