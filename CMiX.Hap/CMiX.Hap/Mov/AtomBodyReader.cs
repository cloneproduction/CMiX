// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Buffers.Binary;
using System.Text;

namespace CMiX.Hap.Mov;

// Reads the big endian fields of an atom body in order. A field past the end of the body is a MovFormatException.
internal ref struct AtomBodyReader
{
    private readonly ReadOnlySpan<byte> body;
    private readonly string type;
    private int position;

    public AtomBodyReader(ReadOnlySpan<byte> body, string type)
    {
        this.body = body;
        this.type = type;
        position = 0;
    }

    public readonly int Position => position;

    public readonly int Remaining => body.Length - position;

    public void Skip(int count) => Take(count);

    public void MoveTo(int offset)
    {
        if (offset < 0 || offset > body.Length)
            throw TooShort();
        position = offset;
    }

    public byte ReadByte() => Take(1)[0];

    public ushort ReadUInt16() => BinaryPrimitives.ReadUInt16BigEndian(Take(2));

    public short ReadInt16() => BinaryPrimitives.ReadInt16BigEndian(Take(2));

    public uint ReadUInt32() => BinaryPrimitives.ReadUInt32BigEndian(Take(4));

    public int ReadInt32() => BinaryPrimitives.ReadInt32BigEndian(Take(4));

    public long ReadInt64() => BinaryPrimitives.ReadInt64BigEndian(Take(8));

    public ulong ReadUInt64() => BinaryPrimitives.ReadUInt64BigEndian(Take(8));

    public double ReadDouble() => BinaryPrimitives.ReadDoubleBigEndian(Take(8));

    public string ReadFourCharacterCode() => Encoding.Latin1.GetString(Take(4));

    // Reads the version byte and skips the three flag bytes of a full atom.
    public byte ReadVersionAndFlags()
    {
        var version = ReadByte();
        Skip(3);
        return version;
    }

    // Reads an entry count and checks that the body holds that many entries of entrySize bytes.
    public int ReadEntryCount(int entrySize)
    {
        var count = ReadUInt32();
        if (count > (ulong)Remaining / (ulong)entrySize)
            throw new MovFormatException($"The atom {type} holds fewer entries than its entry count.");
        return (int)count;
    }

    private ReadOnlySpan<byte> Take(int count)
    {
        if (count > body.Length - position)
            throw TooShort();
        var span = body.Slice(position, count);
        position += count;
        return span;
    }

    private readonly MovFormatException TooShort() => new($"The atom {type} is too short.");
}
