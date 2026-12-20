// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Codec;

// Decodes one HAP sample into the BC blocks of its planes, at the plane offsets of the layout.
// A bad sample gives false and the error. The decoder writes only inside the planes of the layout.
internal static class HapDecoder
{
    public static bool TryDecode(ReadOnlySpan<byte> sample, HapFrameLayout layout, Span<byte> output, out HapDecodeError error)
    {
        error = Decode(sample, layout, output);
        return error == HapDecodeError.None;
    }

    private static HapDecodeError Decode(ReadOnlySpan<byte> sample, HapFrameLayout layout, Span<byte> output)
    {
        if (output.Length < layout.TotalByteCount)
            return HapDecodeError.OutputTooSmall;
        if (!HapSection.TryRead(sample, 0, out var section))
            return HapDecodeError.Truncated;
        if (section.Type == HapSectionType.MultipleImages)
            return DecodeImages(sample[..section.End], section, layout, output);
        if (!HapSectionType.IsTexture(section.Type))
            return HapDecodeError.UnknownSectionType;
        if (layout.PlaneCount != 1)
            return HapDecodeError.MissingPlane;
        return DecodePlane(sample, section, layout, 0, output);
    }

    // The images of the section come in any order. Each one goes to the plane of its texture type.
    // A section of an unknown type is skipped, as the HAP draft asks.
    private static HapDecodeError DecodeImages(ReadOnlySpan<byte> sample, HapSection section, HapFrameLayout layout, Span<byte> output)
    {
        var decodedPlanes = 0;
        var position = section.BodyOffset;
        while (position < section.End)
        {
            if (!HapSection.TryRead(sample, position, out var image))
                return HapDecodeError.Truncated;
            position = image.End;
            if (!HapSectionType.IsTexture(image.Type))
                continue;
            var plane = layout.PlaneIndexOf(HapSectionType.TextureCode(image.Type));
            if (plane < 0 || (decodedPlanes & (1 << plane)) != 0)
                return HapDecodeError.WrongTextureType;
            var error = DecodePlane(sample, image, layout, plane, output);
            if (error != HapDecodeError.None)
                return error;
            decodedPlanes |= 1 << plane;
        }
        if (decodedPlanes != (1 << layout.PlaneCount) - 1)
            return HapDecodeError.MissingPlane;
        return HapDecodeError.None;
    }

    private static HapDecodeError DecodePlane(ReadOnlySpan<byte> sample, HapSection section, HapFrameLayout layout, int plane, Span<byte> output)
    {
        if (HapSectionType.TextureCode(section.Type) != layout.PlaneTextureCode(plane))
            return HapDecodeError.WrongTextureType;
        var target = output.Slice(layout.PlaneOffset(plane), layout.PlaneByteCount(plane));
        var compressor = HapSectionType.Compressor(section.Type);
        if (compressor == HapSectionType.CompressorNone)
            return Copy(section.BodyOf(sample), target);
        if (compressor == HapSectionType.CompressorSnappy)
            return DecodeSnappy(section.BodyOf(sample), target);
        if (compressor == HapSectionType.CompressorChunked)
            return DecodeChunked(sample, section, target);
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

    private static HapDecodeError DecodeChunked(ReadOnlySpan<byte> sample, HapSection section, Span<byte> target)
    {
        if (!HapChunkTable.TryRead(sample, section, out var table))
            return HapDecodeError.BadChunkTable;
        if (table.OutputSize != target.Length)
            return HapDecodeError.WrongPlaneSize;
        foreach (var chunk in table.Chunks)
        {
            if (!TryDecodeChunk(sample, chunk, target))
                return HapDecodeError.BadSnappyData;
        }
        return HapDecodeError.None;
    }

    // HapChunkTable checked the input and the output of the chunk, and the compressor.
    private static bool TryDecodeChunk(ReadOnlySpan<byte> sample, HapChunk chunk, Span<byte> target)
    {
        var input = sample.Slice(chunk.InputOffset, chunk.InputSize);
        var output = target.Slice(chunk.OutputOffset, chunk.OutputSize);
        if (chunk.Compressor == HapSectionType.CompressorSnappy)
            return SnappyBlock.TryDecompressExactly(input, output);
        input.CopyTo(output);
        return true;
    }
}
