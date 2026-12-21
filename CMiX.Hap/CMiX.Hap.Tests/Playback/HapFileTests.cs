// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

public class HapFileTests
{
    [Theory]
    [InlineData("hap")]
    [InlineData("hapq")]
    [InlineData("hap-alpha")]
    public void IsHap_HapFixture_IsTrue(string name)
    {
        Assert.True(HapFile.IsHap(Fixtures.ClipPath(name)));
    }

    [Fact]
    public void IsHap_MovWithAnotherCodec_IsFalse()
    {
        using var folder = TempFolder.Create();
        var path = folder.Write("h264.mov", new MovBuilder { VideoCodecTag = "avc1" }.Build());

        Assert.False(HapFile.IsHap(path));
    }

    [Fact]
    public void IsHap_MovWithoutVideo_IsFalse()
    {
        using var folder = TempFolder.Create();
        var path = folder.Write("audio.mov", new MovBuilder { HasVideo = false, AudioFrameCount = 1024 }.Build());

        Assert.False(HapFile.IsHap(path));
    }

    [Fact]
    public void IsHap_FileThatIsNotMov_IsFalse()
    {
        using var folder = TempFolder.Create();
        var path = folder.Write("clip.mp4", [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12]);

        Assert.False(HapFile.IsHap(path));
    }

    [Theory]
    [InlineData("")]
    [InlineData("D:\\no\\such\\clip.mov")]
    public void IsHap_PathWithoutFile_IsFalse(string path)
    {
        Assert.False(HapFile.IsHap(path));
    }
}
