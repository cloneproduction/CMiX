// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Codec;

// One chunk of a chunked section. The input is in the sample. The output is in the plane.
internal readonly record struct HapChunk(byte Compressor, int InputOffset, int InputSize, int OutputOffset, int OutputSize)
{
    // HapChunkTable checked the input and the output of the chunk, and the compressor.
    public bool TryDecode(ReadOnlySpan<byte> sample, Span<byte> plane)
    {
        var input = sample.Slice(InputOffset, InputSize);
        var output = plane.Slice(OutputOffset, OutputSize);
        if (Compressor == HapSectionType.CompressorSnappy)
            return SnappyBlock.TryDecompressExactly(input, output);
        input.CopyTo(output);
        return true;
    }
}
