// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Mov;
using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

public class ClipFileTests
{
    [Fact]
    public void Dispose_OpenFile_DisposesTheStream()
    {
        var stream = new MemoryStream(new byte[16]);
        var file = new ClipFile(stream);

        file.Dispose();

        Assert.False(stream.CanRead);
    }

    [Fact]
    public void TryRead_RangeInTheStream_CopiesTheBytes()
    {
        using var file = new ClipFile(new MemoryStream([1, 2, 3, 4, 5]));
        var buffer = new byte[4];

        Assert.True(file.TryRead(new ByteRange(1, 3), buffer));

        Assert.Equal([2, 3, 4, 0], buffer);
    }

    [Fact]
    public void TryRead_RangePastTheEnd_GivesFalse()
    {
        using var file = new ClipFile(new MemoryStream([1, 2, 3, 4, 5]));

        Assert.False(file.TryRead(new ByteRange(3, 3), new byte[8]));
    }

    [Fact]
    public void TryRead_BufferSmallerThanTheRange_GivesFalse()
    {
        using var file = new ClipFile(new MemoryStream([1, 2, 3, 4, 5]));

        Assert.False(file.TryRead(new ByteRange(0, 4), new byte[2]));
    }

    [Fact]
    public void TryRead_SampleOfAFixtureFile_GivesTheBytesOfThePacketTable()
    {
        var packets = Fixtures.ReadPackets("hap");
        var packet = packets.PacketsOf(packets.Video)[0];
        using var file = ClipFile.OpenRead(Fixtures.ClipPath("hap"));
        var buffer = new byte[packet.Size];

        Assert.True(file.TryRead(new ByteRange(packet.Position, packet.Size), buffer));

        Assert.Equal(Fixtures.ReadFirstVideoSample("hap"), buffer);
    }
}
