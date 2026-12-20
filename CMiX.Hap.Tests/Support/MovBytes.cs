// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Buffers.Binary;
using System.Text;

namespace CMiX.Hap.Tests.Support;

// Writes the big endian fields and the atoms of a MOV file.
internal static class MovBytes
{
    public static byte[] U8(int value) => [(byte)value];

    public static byte[] U16(int value)
    {
        var bytes = new byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(bytes, (ushort)value);
        return bytes;
    }

    public static byte[] U32(long value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, (uint)value);
        return bytes;
    }

    public static byte[] U64(long value)
    {
        var bytes = new byte[8];
        BinaryPrimitives.WriteUInt64BigEndian(bytes, (ulong)value);
        return bytes;
    }

    public static byte[] Double(double value)
    {
        var bytes = new byte[8];
        BinaryPrimitives.WriteDoubleBigEndian(bytes, value);
        return bytes;
    }

    public static byte[] Code(string fourCharacterCode) => Encoding.Latin1.GetBytes(fourCharacterCode);

    public static byte[] Zeros(int count) => new byte[count];

    public static byte[] Concat(params byte[][] parts) => parts.SelectMany(part => part).ToArray();

    // An atom with a 32 bit size. extraSize makes the size field claim more bytes than the atom holds.
    public static byte[] Atom(string type, int extraSize, params byte[][] parts)
    {
        var body = Concat(parts);
        return Concat(U32(8 + body.Length + extraSize), Code(type), body);
    }

    public static byte[] Atom(string type, params byte[][] parts) => Atom(type, 0, parts);

    // An atom with the size 1 and a 64 bit size after the type.
    public static byte[] LargeAtom(string type, params byte[][] parts)
    {
        var body = Concat(parts);
        return Concat(U32(1), Code(type), U64(16 + body.Length), body);
    }

    // The version byte and the three flag bytes of a full atom.
    public static byte[] VersionAndFlags(int version) => [(byte)version, 0, 0, 0];

    // A sample entry of the stsd atom: size, codec tag, 6 reserved bytes, data reference index 1, then the fields.
    public static byte[] SampleEntry(string codecTag, params byte[][] fields) =>
        Atom(codecTag, Zeros(6), U16(1), Concat(fields));

    // The fixed fields of a sound description version 0 after the data reference index.
    public static byte[] SoundFields(int version, int channels, int sampleSize, int sampleRate) => Concat(
        U16(version), U16(0), U32(0), U16(channels), U16(sampleSize), U16(0), U16(0), U32((long)sampleRate << 16));

    // The fields of a version 2 sound description after the fixed fields, as LPCM with the given flags.
    public static byte[] SoundFieldsVersion2(double sampleRate, int channels, int bits, uint flags, int bytesPerPacket) =>
        Concat(U32(72), Double(sampleRate), U32(channels), U32(0x7F000000), U32(bits), U32(flags), U32(bytesPerPacket), U32(1));
}
