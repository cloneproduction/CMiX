// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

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

    [Fact]
    public void TakesHapOptions_WithoutAFile_IsTrueAndGreysOutNoPlayMode()
    {
        var player = Create();

        Assert.True(player.TakesHapOptions);
        Assert.Empty(player.HapOnlyPlayModes);
    }

    [Fact]
    public void SetAssetFromPath_AHapFile_TakesTheHapOptions()
    {
        var player = Create();

        player.AssetSelector.SetAssetFromPath(HapFixture);

        Assert.True(player.TakesHapOptions);
        Assert.Empty(player.HapOnlyPlayModes);
    }

    [Fact]
    public void SetAssetFromPath_AnotherVideo_GreysOutPingPongAndEject()
    {
        var player = Create();

        player.AssetSelector.SetAssetFromPath(OtherVideo());

        Assert.False(player.TakesHapOptions);
        Assert.Equal([PlayMode.PingPong, PlayMode.PlayOnceAndEject], player.HapOnlyPlayModes);
    }

    [Fact]
    public void SetAssetFromPath_AnotherVideo_TellsTheViewThatTheHapOptionsChanged()
    {
        var player = Create();
        var changed = new List<string>();
        player.PropertyChanged += (s, e) => changed.Add(e.PropertyName);

        player.AssetSelector.SetAssetFromPath(OtherVideo());

        Assert.Contains(nameof(VideoPlayer.TakesHapOptions), changed);
        Assert.Contains(nameof(VideoPlayer.HapOnlyPlayModes), changed);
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
