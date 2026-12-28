// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.BaseControls;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Assets;

// The file walks of the assets, the image test of a folder, an image sequence from a path, and the kind that a selector takes.
public class AssetTests : IDisposable
{
    private readonly TempFolder _tempDir = TempFolder.Create("assets");

    private string Folder => _tempDir.Path;

    public void Dispose() => _tempDir.Dispose();

    private static string WriteFile(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, "x");
        return path;
    }

    private static AssetSelector CreateSelector() =>
        TestServiceProviderFactory.Create().GetRequiredService<AssetSelector>();

    [Fact]
    public void CollectAssetFilePaths_AFileAndAFolder_GivesTheFileAndEveryFileOfTheFolder()
    {
        var file = WriteFile(Path.Combine(Folder, "single.png"));
        var dropped = Path.Combine(Folder, "dropped");
        var top = WriteFile(Path.Combine(dropped, "top.png"));
        var nested = WriteFile(Path.Combine(dropped, "sub", "nested.obj"));
        var assetManager = new AssetManager(new AssetRepository());

        var result = assetManager.CollectAssetFilePaths([file, dropped]);

        Assert.Equal(file, result[0]);
        Assert.Equal(new[] { nested, top }.OrderBy(p => p), result.Skip(1).OrderBy(p => p));
    }

    [Fact]
    public void CollectAssetFilePaths_AMissingPath_GivesNothing()
    {
        var assetManager = new AssetManager(new AssetRepository());

        var result = assetManager.CollectAssetFilePaths([Path.Combine(Folder, "missing")]);

        Assert.Empty(result);
    }

    [Fact]
    public void ContainsImages_AFolderWithAnImage_IsTrue()
    {
        File.WriteAllText(Path.Combine(Folder, "frame_0001.png"), "x");

        Assert.True(AssetTypes.ContainsImages(Folder));
    }

    [Fact]
    public void ContainsImages_AFolderWithoutImages_IsFalse()
    {
        File.WriteAllText(Path.Combine(Folder, "notes.txt"), "x");
        File.WriteAllText(Path.Combine(Folder, "clip.mp4"), "x");

        Assert.False(AssetTypes.ContainsImages(Folder));
    }

    [Fact]
    public void ContainsImages_AnImageInASubFolder_IsFalse()
    {
        WriteFile(Path.Combine(Folder, "sub", "frame.png"));

        Assert.False(AssetTypes.ContainsImages(Folder));
    }

    [Fact]
    public void ContainsImages_AMissingFolder_IsFalse()
    {
        Assert.False(AssetTypes.ContainsImages(Path.Combine(Folder, "missing")));
    }

    [Fact]
    public void SetAssetFromPath_WithFolder_AddsImageSequence()
    {
        var selector = CreateSelector();

        selector.SetAssetFromPath(Folder);

        var sequence = Assert.Single(selector.AssetRepository.ImageSequences);
        Assert.Equal(Folder, sequence.FilePath);
        Assert.Equal(Folder, selector.FilePath.Value);
        Assert.Same(sequence, selector.Asset);
    }

    [Fact]
    public void SetAssetFromPath_WithSameFolderTwice_KeepsOneImageSequence()
    {
        var selector = CreateSelector();

        selector.SetAssetFromPath(Folder);
        var first = selector.Asset;
        selector.SetAssetFromPath(Folder);

        Assert.Single(selector.AssetRepository.ImageSequences);
        Assert.Same(first, selector.Asset);
    }

    [Fact]
    public void FromModel_WithFolderPath_CreatesImageSequence()
    {
        var selector = CreateSelector();
        var model = new AssetSelectorModel { FilePath = new GenericValueModel<string>(Folder) };

        selector.FromModel(model);

        Assert.IsType<FolderAsset>(selector.Asset);
        Assert.Single(selector.AssetRepository.ImageSequences);
    }

    [Fact]
    public void SetAssetFromPath_WithMissingPath_CreatesNoAsset()
    {
        var selector = CreateSelector();

        selector.SetAssetFromPath(Path.Combine(Folder, "missing"));

        Assert.Null(selector.Asset);
        Assert.Empty(selector.AssetRepository.ImageSequences);
    }

    [Fact]
    public void FindByPath_ALut_GivesTheAsset()
    {
        var path = WriteFile(Path.Combine(Folder, "look.cube"));
        var assetManager = new AssetManager(new AssetRepository());

        assetManager.CreateAssetFromPath(path);

        var lut = Assert.Single(assetManager.AssetRepository.Luts);
        Assert.Equal(AssetKind.Lut, lut.Kind);
        Assert.Same(lut, assetManager.AssetRepository.FindByPath(path));
    }

    [Fact]
    public void Add_AVideoAndAFolder_PutsBothInMedia()
    {
        var repository = new AssetRepository();
        var video = new FileAsset(Path.Combine(Folder, "clip.mp4"), AssetKind.Video);
        var sequence = new FolderAsset(Path.Combine(Folder, "frames"));

        repository.Add(video);
        repository.Add(sequence);

        Assert.Equal(new IAsset[] { video, sequence }, repository.Media);
        Assert.Same(video, Assert.Single(repository.Videos));
        Assert.Same(sequence, Assert.Single(repository.ImageSequences));
    }

    [Fact]
    public void Add_AnImage_LeavesMediaEmpty()
    {
        var repository = new AssetRepository();

        repository.Add(new FileAsset(Path.Combine(Folder, "still.png"), AssetKind.Image));

        Assert.Empty(repository.Media);
        Assert.Single(repository.Images);
    }

    [Fact]
    public void SetAssetFromPath_AFileOfAnotherKind_AddsNothing()
    {
        var selector = CreateSelector().OfKind(AssetKind.Image);
        var video = WriteFile(Path.Combine(Folder, "clip.mp4"));

        selector.SetAssetFromPath(video);

        Assert.Empty(selector.AssetRepository.Videos);
        Assert.Null(selector.Asset);
        Assert.True(string.IsNullOrEmpty(selector.FilePath.Value));
    }

    [Fact]
    public void SetAssetFromPath_AKnownAssetOfAnotherKind_KeepsThePath()
    {
        var selector = CreateSelector().OfKind(AssetKind.Lut);
        var image = WriteFile(Path.Combine(Folder, "one.png"));
        selector.AssetRepository.Add(new FileAsset(image, AssetKind.Image));

        selector.SetAssetFromPath(image);

        Assert.Null(selector.Asset);
        Assert.True(string.IsNullOrEmpty(selector.FilePath.Value));
    }

    [Fact]
    public void FromModel_APathOfAnotherKind_KeepsThePathAndGivesNoAsset()
    {
        var selector = CreateSelector().OfKind(AssetKind.Geometry);
        var image = WriteFile(Path.Combine(Folder, "one.png"));
        var model = new AssetSelectorModel { FilePath = new GenericValueModel<string>(image) };

        selector.FromModel(model);

        Assert.Equal(image, selector.FilePath.Value);
        Assert.Null(selector.Asset);
        Assert.Empty(selector.AssetRepository.Images);
    }

    [Fact]
    public void SetAssetFromPath_AFileOfItsKind_SelectsTheAsset()
    {
        var selector = CreateSelector().OfKind(AssetKind.Lut);
        var lut = WriteFile(Path.Combine(Folder, "look.cube"));

        selector.SetAssetFromPath(lut);

        Assert.Same(Assert.Single(selector.AssetRepository.Luts), selector.Asset);
    }

    [Fact]
    public void SetAssetFromPath_AnImageInAVideoSelector_SelectsItsFolder()
    {
        var selector = CreateSelector().OfKind(AssetKind.Video);
        var image = WriteFile(Path.Combine(Folder, "frame_0001.png"));

        selector.SetAssetFromPath(image);

        var sequence = Assert.Single(selector.AssetRepository.ImageSequences);
        Assert.Equal(Folder, sequence.FilePath);
        Assert.Equal(Folder, selector.FilePath.Value);
        Assert.Same(sequence, selector.Asset);
        Assert.Empty(selector.AssetRepository.Images);
    }

    [Fact]
    public void SetAssetFromPath_TwoImagesOfOneFolderInAVideoSelector_KeepsOneImageSequence()
    {
        var selector = CreateSelector().OfKind(AssetKind.Video);
        var first = WriteFile(Path.Combine(Folder, "frame_0001.png"));
        var second = WriteFile(Path.Combine(Folder, "frame_0002.png"));

        selector.SetAssetFromPath(first);
        var sequence = selector.Asset;
        selector.SetAssetFromPath(second);

        Assert.Single(selector.AssetRepository.ImageSequences);
        Assert.Single(selector.AssetRepository.Media);
        Assert.Same(sequence, selector.Asset);
    }

    [Fact]
    public void FindOrAddAsset_TwoImagesOfOneFolderInAVideoSelector_GivesOneImageSequence()
    {
        var selector = CreateSelector().OfKind(AssetKind.Video);
        var first = WriteFile(Path.Combine(Folder, "frame_0001.png"));
        var second = WriteFile(Path.Combine(Folder, "frame_0002.png"));

        var asset = selector.FindOrAddAsset(first);

        Assert.Same(asset, selector.FindOrAddAsset(second));
        Assert.Single(selector.AssetRepository.ImageSequences);
        Assert.Single(selector.AssetRepository.Media);
    }

    [Fact]
    public void FindOrAddAsset_OneFileTwice_GivesOneAsset()
    {
        var selector = CreateSelector().OfKind(AssetKind.Image);
        var image = WriteFile(Path.Combine(Folder, "still.png"));

        var asset = selector.FindOrAddAsset(image);

        Assert.Same(asset, selector.FindOrAddAsset(image));
        Assert.Single(selector.AssetRepository.Images);
    }

    [Fact]
    public void FindOrAddAsset_AKnownAssetOfAnotherKind_GivesNull()
    {
        var selector = CreateSelector().OfKind(AssetKind.Image);
        var video = WriteFile(Path.Combine(Folder, "clip.mp4"));
        selector.AssetRepository.Add(new FileAsset(video, AssetKind.Video));

        Assert.Null(selector.FindOrAddAsset(video));
        Assert.Null(selector.FindOrAddAsset(video));
        Assert.Single(selector.AssetRepository.Videos);
    }

    [Fact]
    public void SetAssetFromPath_AVideoInAVideoSelector_SelectsTheVideo()
    {
        var selector = CreateSelector().OfKind(AssetKind.Video);
        var video = WriteFile(Path.Combine(Folder, "clip.mp4"));

        selector.SetAssetFromPath(video);

        Assert.Same(Assert.Single(selector.AssetRepository.Videos), selector.Asset);
        Assert.Equal(video, selector.FilePath.Value);
        Assert.Empty(selector.AssetRepository.ImageSequences);
    }

    [Fact]
    public void SetAssetFromPath_AnImageInAnImageSelector_SelectsTheImage()
    {
        var selector = CreateSelector().OfKind(AssetKind.Image);
        var image = WriteFile(Path.Combine(Folder, "still.png"));

        selector.SetAssetFromPath(image);

        Assert.Same(Assert.Single(selector.AssetRepository.Images), selector.Asset);
        Assert.Equal(image, selector.FilePath.Value);
        Assert.Empty(selector.AssetRepository.ImageSequences);
    }

    [Fact]
    public void Name_OfAFolderAsset_IsTheLastFolderName()
    {
        var path = Path.Combine(Path.GetTempPath(), "frames");

        Assert.Equal("frames", new FolderAsset(path).Name);
        Assert.Equal("frames", new FolderAsset(path + Path.DirectorySeparatorChar).Name);
    }
}
