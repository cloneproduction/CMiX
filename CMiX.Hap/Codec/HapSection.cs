// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Buffers.Binary;

namespace CMiX.Hap.Codec;

// One HAP section. BodyOffset and End are offsets in the data that TryRead got.
// The header is 3 bytes of size, little endian, then the type byte. A size of 0 means that a 4 byte size follows.
internal readonly record struct HapSection(byte Type, int BodyOffset, int BodySize)
{
    private const int ShortHeaderLength = 4;
    private const int LongHeaderLength = 8;

    public int End => BodyOffset + BodySize;

    public ReadOnlySpan<byte> BodyOf(ReadOnlySpan<byte> data) => data.Slice(BodyOffset, BodySize);

    // Reads the section that starts at start. The section must end inside data.
    public static bool TryRead(ReadOnlySpan<byte> data, int start, out HapSection section)
    {
        section = default;
        if (start < 0 || data.Length - start < ShortHeaderLength)
            return false;
        var header = data.Slice(start);
        long size = header[0] | (header[1] << 8) | (header[2] << 16);
        var headerLength = ShortHeaderLength;
        if (size == 0)
        {
            if (header.Length < LongHeaderLength)
                return false;
            size = BinaryPrimitives.ReadUInt32LittleEndian(header.Slice(ShortHeaderLength));
            headerLength = LongHeaderLength;
        }
        if (size > header.Length - headerLength)
            return false;
        section = new HapSection(header[3], start + headerLength, (int)size);
        return true;
    }
}
