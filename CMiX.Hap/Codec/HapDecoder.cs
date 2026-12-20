// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Codec;

// Decodes one HAP sample into the BC blocks of its planes, at the plane offsets of the layout.
// A bad sample gives false and the error. The decoder writes only inside the planes of the layout.
internal static class HapDecoder
{
    // Decodes the chunks of a chunked section in order on this thread.
    public static bool TryDecode(ReadOnlySpan<byte> sample, HapFrameLayout layout, Span<byte> output, out HapDecodeError error)
    {
        error = Decode(sample, layout, output, new SerialChunks());
        return error == HapDecodeError.None;
    }

    // Decodes the chunks of a chunked section on pool threads, and waits for all of them.
    // The result and the error are the same as the result and the error of TryDecode.
    public static bool TryDecodeParallel(ReadOnlyMemory<byte> sample, HapFrameLayout layout, Memory<byte> output, out HapDecodeError error)
    {
        error = Decode(sample.Span, layout, output.Span, new ParallelChunks(sample, output));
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

    private static HapDecodeError Decode<TChunks>(ReadOnlySpan<byte> sample, HapFrameLayout layout, Span<byte> output, TChunks chunks)
        where TChunks : struct, IHapChunkDecoder
    {
        if (output.Length < layout.TotalByteCount)
            return HapDecodeError.OutputTooSmall;
        if (!HapSection.TryRead(sample, 0, out var section))
            return HapDecodeError.Truncated;
        if (section.Type == HapSectionType.MultipleImages)
            return DecodeImages(sample[..section.End], section, layout, output, chunks);
        if (!HapSectionType.IsTexture(section.Type))
            return HapDecodeError.UnknownSectionType;
        if (layout.PlaneCount != 1)
            return HapDecodeError.MissingPlane;
        return DecodePlane(sample, section, layout, 0, output, chunks);
    }

    // The images of the section come in any order. Each one goes to the plane of its texture type.
    // A section of an unknown type is skipped, as the HAP draft asks.
    private static HapDecodeError DecodeImages<TChunks>(ReadOnlySpan<byte> sample, HapSection section, HapFrameLayout layout, Span<byte> output, TChunks chunks)
        where TChunks : struct, IHapChunkDecoder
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
            var error = DecodePlane(sample, image, layout, plane, output, chunks);
            if (error != HapDecodeError.None)
                return error;
            decodedPlanes |= 1 << plane;
        }
        if (decodedPlanes != (1 << layout.PlaneCount) - 1)
            return HapDecodeError.MissingPlane;
        return HapDecodeError.None;
    }

    private static HapDecodeError DecodePlane<TChunks>(ReadOnlySpan<byte> sample, HapSection section, HapFrameLayout layout, int plane, Span<byte> output, TChunks chunks)
        where TChunks : struct, IHapChunkDecoder
    {
        if (HapSectionType.TextureCode(section.Type) != layout.PlaneTextureCode(plane))
            return HapDecodeError.WrongTextureType;
        var planeOffset = layout.PlaneOffset(plane);
        var target = output.Slice(planeOffset, layout.PlaneByteCount(plane));
        var compressor = HapSectionType.Compressor(section.Type);
        if (compressor == HapSectionType.CompressorNone)
            return Copy(section.BodyOf(sample), target);
        if (compressor == HapSectionType.CompressorSnappy)
            return DecodeSnappy(section.BodyOf(sample), target);
        if (compressor == HapSectionType.CompressorChunked)
            return DecodeChunked(sample, section, target, planeOffset, chunks);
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

    private static HapDecodeError DecodeChunked<TChunks>(ReadOnlySpan<byte> sample, HapSection section, Span<byte> target, int planeOffset, TChunks chunks)
        where TChunks : struct, IHapChunkDecoder
    {
        if (!HapChunkTable.TryRead(sample, section, out var table))
            return HapDecodeError.BadChunkTable;
        if (table.OutputSize != target.Length)
            return HapDecodeError.WrongPlaneSize;
        if (!chunks.TryDecodeChunks(sample, table, target, planeOffset))
            return HapDecodeError.BadSnappyData;
        return HapDecodeError.None;
    }

    private readonly struct SerialChunks : IHapChunkDecoder
    {
        public bool TryDecodeChunks(ReadOnlySpan<byte> sample, HapChunkTable table, Span<byte> plane, int planeOffset) =>
            table.TryDecodeChunks(sample, plane);
    }

    // Holds the sample and the output as memory, so that pool threads can reach them.
    private readonly struct ParallelChunks(ReadOnlyMemory<byte> sample, Memory<byte> output) : IHapChunkDecoder
    {
        public bool TryDecodeChunks(ReadOnlySpan<byte> sampleSpan, HapChunkTable table, Span<byte> plane, int planeOffset)
        {
            if (table.Chunks.Count < 2)
                return table.TryDecodeChunks(sampleSpan, plane);
            var batch = new HapChunkBatch(table, sample, output.Slice(planeOffset, table.OutputSize));
            return batch.TryDecode();
        }
    }
}
