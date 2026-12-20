// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Mov;
using static CMiX.Hap.Tests.Support.MovBytes;

namespace CMiX.Hap.Tests.Mov;

// A file can nest the container atoms of a track in each other. The reader refuses a deep nest with an error.
public class MovReaderNestedAtomsTests
{
    [Fact]
    public void Read_ContainersNested20000Deep_ThrowsTheFormatError()
    {
        var file = FileWithNestedContainers(20000);

        var error = Assert.Throws<MovFormatException>(() => MovReader.Read(new MemoryStream(file)));

        Assert.Contains("nested deeper", error.Message);
    }

    [Fact]
    public void Read_ContainersNested8Deep_ReadsTheTrack()
    {
        var file = FileWithNestedContainers(7);

        var error = Assert.Throws<MovFormatException>(() => MovReader.Read(new MemoryStream(file)));

        Assert.Equal("The file has no video track.", error.Message);
    }

    // moov, trak, then depth mdia atoms in each other. The trak atom is level 1.
    private static byte[] FileWithNestedContainers(int depth)
    {
        var inner = Atom("mdhd", Zeros(24));
        for (var level = 0; level < depth; level++)
            inner = Atom("mdia", inner);
        return Concat(Atom("ftyp", Code("qt  ")), Atom("moov", Atom("trak", inner)));
    }
}
