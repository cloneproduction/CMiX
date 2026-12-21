// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets;
using CMiX.Core.Tests.Support;
using Xunit;

namespace CMiX.Core.Tests.Assets;

public class MediaKindsTests : IDisposable
{
    private readonly TempFolder _tempDir = TempFolder.Create("media-kinds");

    public void Dispose() => _tempDir.Dispose();

    private static string HapFixture => Path.Combine(AppContext.BaseDirectory, "Assets", "Fixtures", "hap-noaudio.mov");

    [Fact]
    public void Of_AHapFixture_IsHap()
    {
        Assert.Equal(MediaKind.Hap, MediaKinds.Of(HapFixture));
    }

    [Fact]
    public void Of_AnMp4NameOfAMissingFile_IsVideo()
    {
        Assert.Equal(MediaKind.Video, MediaKinds.Of(Path.Combine(_tempDir.Path, "missing.mp4")));
    }

    [Fact]
    public void Of_AFolderWithOnePng_IsImageSequence()
    {
        var folder = Path.Combine(_tempDir.Path, "frames");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "frame0001.png"), "png");

        Assert.Equal(MediaKind.ImageSequence, MediaKinds.Of(folder));
    }

    [Fact]
    public void Of_AnEmptyFolder_IsImageSequence()
    {
        var folder = Path.Combine(_tempDir.Path, "empty");
        Directory.CreateDirectory(folder);

        Assert.Equal(MediaKind.ImageSequence, MediaKinds.Of(folder));
    }

    [Fact]
    public void Of_ATextFile_IsNone()
    {
        var path = Path.Combine(_tempDir.Path, "notes.txt");
        File.WriteAllText(path, "text");

        Assert.Equal(MediaKind.None, MediaKinds.Of(path));
    }

    [Fact]
    public void Of_AnEmptyPath_IsNone()
    {
        Assert.Equal(MediaKind.None, MediaKinds.Of(string.Empty));
    }

    [Fact]
    public void Of_AHapFileAsset_IsTheKindOfItsPath()
    {
        var asset = new FileAsset(HapFixture, AssetKind.Video);

        Assert.Equal(MediaKinds.Of(HapFixture), MediaKinds.Of(asset));
    }

    [Fact]
    public void Of_AVideoFileAssetThatIsNotHap_IsTheKindOfItsPath()
    {
        var path = Path.Combine(_tempDir.Path, "clip.mp4");
        File.WriteAllText(path, "not a mov");
        var asset = new FileAsset(path, AssetKind.Video);

        Assert.Equal(MediaKinds.Of(path), MediaKinds.Of(asset));
    }

    [Fact]
    public void Of_AFolderAsset_IsTheKindOfItsPath()
    {
        var folder = Path.Combine(_tempDir.Path, "frames");
        Directory.CreateDirectory(folder);

        Assert.Equal(MediaKinds.Of(folder), MediaKinds.Of(new FolderAsset(folder)));
    }
}
