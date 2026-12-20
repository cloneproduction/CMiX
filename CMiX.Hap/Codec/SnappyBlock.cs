// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Snappier;

namespace CMiX.Hap.Codec;

// Reads Snappy blocks and gives false for a bad block. Snappier throws InvalidDataException for a bad block.
internal static class SnappyBlock
{
    public static bool TryGetLength(ReadOnlySpan<byte> block, out int length)
    {
        try
        {
            length = Snappy.GetUncompressedLength(block);
            return true;
        }
        catch (InvalidDataException)
        {
            length = 0;
            return false;
        }
    }

    // The block must fill output exactly.
    public static bool TryDecompressExactly(ReadOnlySpan<byte> block, Span<byte> output)
    {
        try
        {
            if (!Snappy.TryDecompress(block, output, out var written))
                return false;
            return written == output.Length;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }
}
