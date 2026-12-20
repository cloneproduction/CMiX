// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Codec;

// Decodes the first video sample of the ffmpeg fixtures. Every fixture is 64 x 64.
public class HapDecoderFixtureTests
{
    private const int Size = 64;

    [Theory]
    [InlineData("hap", HapType.Hap, 2048)]
    [InlineData("hap-nosnappy", HapType.Hap, 2048)]
    [InlineData("hap-alpha", HapType.HapAlpha, 4096)]
    [InlineData("hapq", HapType.HapQ, 4096)]
    [InlineData("hapq-chunks4", HapType.HapQ, 4096)]
    public void TryDecode_FirstSampleOfAFixture_GivesTheBlockBytesOfTheLayout(string name, HapType type, int byteCount)
    {
        var layout = LayoutOf(name);
        var output = new byte[byteCount];

        var decoded = HapDecoder.TryDecode(FirstVideoSample(name), layout, output, out var error);

        Assert.True(decoded, error.ToString());
        Assert.Equal(type, layout.Type);
        Assert.Equal(byteCount, layout.TotalByteCount);
        Assert.Contains(output, value => value != 0);
    }

    [Theory]
    [InlineData("hap", "hap-nosnappy")]
    [InlineData("hapq", "hapq-chunks4")]
    public void TryDecode_SamePictureWithAnotherCompressor_GivesTheSameBytes(string first, string second)
    {
        Assert.Equal(Decode(first), Decode(second));
    }

    private static byte[] Decode(string name)
    {
        var layout = LayoutOf(name);
        var output = new byte[layout.TotalByteCount];
        Assert.True(HapDecoder.TryDecode(FirstVideoSample(name), layout, output, out _));
        return output;
    }

    private static HapFrameLayout LayoutOf(string name)
    {
        var tag = Fixtures.ReadPackets(name).Video.CodecTag;
        Assert.True(HapCodecTag.TryParse(tag, out var type), tag);
        return HapFrameLayout.For(type, Size, Size);
    }

    private static byte[] FirstVideoSample(string name)
    {
        var packets = Fixtures.ReadPackets(name);
        var packet = packets.PacketsOf(packets.Video)[0];
        using var file = File.OpenRead(Fixtures.ClipPath(name));
        file.Position = packet.Position;
        var sample = new byte[packet.Size];
        file.ReadExactly(sample);
        return sample;
    }
}
