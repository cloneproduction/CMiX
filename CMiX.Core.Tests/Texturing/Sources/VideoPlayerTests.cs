// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets;
using CMiX.Core.Factories;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Sources;
using CMiX.Hap.Playback;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Texturing.Sources;

public class VideoPlayerTests : IDisposable
{
    private readonly TempFolder _tempDir = TempFolder.Create("video-player");

    public void Dispose() => _tempDir.Dispose();

    private static VideoPlayer Create() =>
        (VideoPlayer)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(VideoPlayer));

    private static string HapFixture => Path.Combine(AppContext.BaseDirectory, "Assets", "Fixtures", "hap-noaudio.mov");

    private string OtherVideo()
    {
        var path = Path.Combine(_tempDir.Path, "clip.mp4");
        File.WriteAllText(path, "not a mov");
        return path;
    }

    private static readonly PlayMode[] PlayModesOfHapOnly = [PlayMode.PingPong, PlayMode.PlayOnceAndEject];

    [Fact]
    public void Create_WithoutAPath_TakesEveryOptionAndEveryPlayMode()
    {
        var player = Create();

        Assert.Equal(MediaKind.None, player.MediaKind);
        Assert.True(player.TakesDirection);
        Assert.True(player.TakesVolume);
        Assert.True(player.TakesSpeed);
        Assert.True(player.TakesFPS);
        Assert.Empty(player.PlayModesNotTaken);
    }

    [Fact]
    public void SetAssetFromPath_AHapFile_TakesEverythingButFPS()
    {
        var player = Create();

        player.AssetSelector.SetAssetFromPath(HapFixture);

        Assert.Equal(MediaKind.Hap, player.MediaKind);
        Assert.True(player.TakesDirection);
        Assert.True(player.TakesVolume);
        Assert.True(player.TakesSpeed);
        Assert.False(player.TakesFPS);
        Assert.Empty(player.PlayModesNotTaken);
    }

    [Fact]
    public void SetAssetFromPath_AnotherVideo_GreysOutDirectionFPSPingPongAndEject()
    {
        var player = Create();

        player.AssetSelector.SetAssetFromPath(OtherVideo());

        Assert.Equal(MediaKind.Video, player.MediaKind);
        Assert.False(player.TakesDirection);
        Assert.True(player.TakesVolume);
        Assert.True(player.TakesSpeed);
        Assert.False(player.TakesFPS);
        Assert.Equal(PlayModesOfHapOnly, player.PlayModesNotTaken);
    }

    [Fact]
    public void SetAssetFromPath_AFolder_TakesOnlyFPSAndThePlayModesOfASequence()
    {
        var player = Create();

        player.AssetSelector.SetAssetFromPath(_tempDir.Path);

        Assert.Equal(MediaKind.ImageSequence, player.MediaKind);
        Assert.False(player.TakesDirection);
        Assert.False(player.TakesVolume);
        Assert.False(player.TakesSpeed);
        Assert.True(player.TakesFPS);
        Assert.Equal(PlayModesOfHapOnly, player.PlayModesNotTaken);
    }

    [Fact]
    public void SetAssetFromPath_AnImage_PlaysItsFolderAsAnImageSequence()
    {
        var player = Create();
        var image = Path.Combine(_tempDir.Path, "frame_0001.png");
        File.WriteAllText(image, "x");

        player.AssetSelector.SetAssetFromPath(image);

        Assert.Equal(MediaKind.ImageSequence, player.MediaKind);
        Assert.Equal(_tempDir.Path, player.AssetSelector.FilePath.Value);
    }

    [Fact]
    public void SetAssetFromPath_AFolderAfterAFile_TellsTheViewThatEveryFlagChanged()
    {
        var player = Create();
        player.AssetSelector.SetAssetFromPath(OtherVideo());
        var changed = new List<string>();
        player.PropertyChanged += (s, e) => changed.Add(e.PropertyName);

        player.AssetSelector.SetAssetFromPath(_tempDir.Path);

        Assert.Contains(nameof(VideoPlayer.MediaKind), changed);
        Assert.Contains(nameof(VideoPlayer.TakesDirection), changed);
        Assert.Contains(nameof(VideoPlayer.TakesVolume), changed);
        Assert.Contains(nameof(VideoPlayer.TakesSpeed), changed);
        Assert.Contains(nameof(VideoPlayer.TakesFPS), changed);
        Assert.Contains(nameof(VideoPlayer.PlayModesNotTaken), changed);
    }

    [Fact]
    public void FromModel_AFolderNotInTheRepository_TakesTheFlagsOfASequence()
    {
        var saved = Create();
        saved.AssetSelector.SetAssetFromPath(_tempDir.Path);
        var model = saved.ToModel();

        var player = Create();
        player.FromModel(model);

        Assert.IsType<FolderAsset>(player.AssetSelector.Asset);
        Assert.Equal(MediaKind.ImageSequence, player.MediaKind);
        Assert.False(player.TakesDirection);
        Assert.False(player.TakesVolume);
        Assert.False(player.TakesSpeed);
        Assert.True(player.TakesFPS);
        Assert.Equal(PlayModesOfHapOnly, player.PlayModesNotTaken);
    }

    [Fact]
    public void SetAssetFromPath_AnotherVideo_KeepsThePlayModeAndTheDirection()
    {
        var player = Create();
        player.PlayMode.Value = PlayMode.PingPong;
        player.Direction.Value = PlayDirection.Backward;

        player.AssetSelector.SetAssetFromPath(OtherVideo());

        Assert.Equal(PlayMode.PingPong, player.PlayMode.Value);
        Assert.Equal(PlayDirection.Backward, player.Direction.Value);
    }
}
