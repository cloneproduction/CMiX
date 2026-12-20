// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Mov;
using static CMiX.Hap.Tests.Support.MovBytes;

namespace CMiX.Hap.Tests.Mov;

public class AtomReaderTests
{
    [Fact]
    public void ReadHeaders_SizeZero_GoesToTheEndOfTheParent()
    {
        var bytes = Concat(Atom("free", Zeros(4)), U32(0), Code("mdat"), Zeros(20));

        var headers = Read(bytes);

        Assert.Equal(2, headers.Count);
        Assert.Equal(new AtomHeader("mdat", 12, 8, 20), headers[1]);
    }

    [Fact]
    public void ReadHeaders_LargeSize_ReadsThe64BitSize()
    {
        var bytes = LargeAtom("mdat", Zeros(30));

        var header = Assert.Single(Read(bytes));

        Assert.Equal(16, header.HeaderSize);
        Assert.Equal(16, header.BodyOffset);
        Assert.Equal(30, header.BodySize);
    }

    [Fact]
    public void ReadHeaders_FewBytesAfterTheLastAtom_SkipsThem()
    {
        var bytes = Concat(Atom("free", Zeros(4)), Zeros(4));

        Assert.Single(Read(bytes));
    }

    [Fact]
    public void ReadHeaders_SizeSmallerThanTheHeader_ThrowsMovFormatException()
    {
        var bytes = Concat(U32(4), Code("free"), Zeros(8));

        var error = Assert.Throws<MovFormatException>(() => Read(bytes));

        Assert.Equal("The atom free at byte 0 has a size smaller than its header.", error.Message);
    }

    private static List<AtomHeader> Read(byte[] bytes) =>
        new AtomReader(new MemoryStream(bytes)).ReadHeaders(0, bytes.Length).ToList();
}
