// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets;
using CMiX.Core.Tests.Support;
using Xunit;

namespace CMiX.Core.Tests.Assets;

public class FileAssetTests : IDisposable
{
    private readonly TempFolder _tempDir = TempFolder.Create("file-asset");

    public void Dispose() => _tempDir.Dispose();

    private static string HapFixture => Path.Combine(AppContext.BaseDirectory, "Assets", "Fixtures", "hap-noaudio.mov");

    [Fact]
    public void IsHap_AHapVideo_IsTrue()
    {
        Assert.True(new FileAsset(HapFixture, AssetKind.Video).IsHap);
    }

    [Fact]
    public void IsHap_AVideoThatIsNotHap_IsFalse()
    {
        var path = Path.Combine(_tempDir.Path, "clip.mp4");
        File.WriteAllText(path, "not a mov");

        Assert.False(new FileAsset(path, AssetKind.Video).IsHap);
    }

    [Fact]
    public void IsHap_AHapFileOfAnotherKind_IsFalse()
    {
        Assert.False(new FileAsset(HapFixture, AssetKind.Image).IsHap);
    }

    [Fact]
    public void IsHap_AVideoWithoutFile_IsFalse()
    {
        Assert.False(new FileAsset(Path.Combine(_tempDir.Path, "missing.mov"), AssetKind.Video).IsHap);
    }
}
