// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Buffers.Binary;
using System.Text;

namespace CMiX.Hap.Mov;

// Reads the atom headers of a seekable stream within a range, and the bodies of atoms.
// A size of 1 means a 64 bit size follows the type. A size of 0 means the atom goes to the end of its parent.
// Fewer than 8 bytes at the end of a range are skipped.
internal sealed class AtomReader
{
    private const int HeaderSize = 8;
    private const int LargeHeaderSize = 16;

    private readonly Stream stream;

    public AtomReader(Stream stream)
    {
        this.stream = stream;
    }

    public long Length => stream.Length;

    // The headers of the atoms from start to end, in stream order. Each header is read when the caller asks for it,
    // so a search stops at the atom it finds.
    public IEnumerable<AtomHeader> ReadHeaders(long start, long end)
    {
        var position = start;
        while (end - position >= HeaderSize)
        {
            var header = ReadHeader(position, end);
            yield return header;
            position = header.End;
        }
    }

    public IEnumerable<AtomHeader> ReadChildren(AtomHeader parent) => ReadHeaders(parent.BodyOffset, parent.End);

    public byte[] ReadBody(AtomHeader atom)
    {
        if (atom.BodySize > Array.MaxLength)
            throw new MovFormatException($"The atom {atom.Type} at byte {atom.Offset} is too large to read.");
        var body = new byte[atom.BodySize];
        stream.Position = atom.BodyOffset;
        stream.ReadExactly(body);
        return body;
    }

    private AtomHeader ReadHeader(long position, long parentEnd)
    {
        Span<byte> bytes = stackalloc byte[LargeHeaderSize];
        stream.Position = position;
        stream.ReadExactly(bytes[..HeaderSize]);
        var type = Encoding.Latin1.GetString(bytes.Slice(4, 4));
        long size = BinaryPrimitives.ReadUInt32BigEndian(bytes);
        var headerSize = HeaderSize;
        if (size == 1)
        {
            if (parentEnd - position < LargeHeaderSize)
                throw PastParent(type, position);
            stream.ReadExactly(bytes[HeaderSize..]);
            var largeSize = BinaryPrimitives.ReadUInt64BigEndian(bytes[HeaderSize..]);
            if (largeSize > long.MaxValue)
                throw PastParent(type, position);
            size = (long)largeSize;
            headerSize = LargeHeaderSize;
        }
        else if (size == 0)
        {
            size = parentEnd - position;
        }
        if (size < headerSize)
            throw new MovFormatException($"The atom {type} at byte {position} has a size smaller than its header.");
        if (size > parentEnd - position)
            throw PastParent(type, position);
        return new AtomHeader(type, position, headerSize, size - headerSize);
    }

    private static MovFormatException PastParent(string type, long position) =>
        new($"The atom {type} at byte {position} ends past the end of its parent.");
}
