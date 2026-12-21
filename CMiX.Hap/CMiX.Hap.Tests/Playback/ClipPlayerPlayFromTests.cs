// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

// The hap fixture has 10 frames at 30 fps and 16000 audio frames at 48 kHz. Frame k shows from the time k / 30 after
// the play.
public class ClipPlayerPlayFromTests
{
    private const string Name = "hap";
    private const double EngineFramesPerSecond = PlayerPolling.EngineFramesPerSecond;

    private static Transport Paused => new();

    private static Transport Playing => new() { Playing = true };

    [Fact]
    public void PlayFrom_AnchorOfAnotherPlayer_ShowsItsFrame()
    {
        using var source = OpenReady(Fixtures.ClipPath(Name));
        using var player = OpenReady(Fixtures.ClipPath(Name));
        source.Update(Playing, 0, EngineFramesPerSecond);

        PlayerPolling.PlayFromUntilFrame(player, source.Anchor!, Paused, MiddleOf(5), 5);

        Assert.Equal(5, player.Position.Frame);
        Assert.Equal(FixtureClip.DecodeDirectly(Name, 5), player.Frame!.Bytes.ToArray());
    }

    [Fact]
    public void PlayFrom_Connected_AnchorStillFollowsThePins()
    {
        using var source = OpenReady(Fixtures.ClipPath(Name));
        using var player = OpenReady(Fixtures.ClipPath(Name));
        source.Update(Playing, 0, EngineFramesPerSecond);

        player.PlayFrom(source.Anchor!, Paused with { SeekFrame = 7, DoSeek = true }, MiddleOf(2), EngineFramesPerSecond);

        Assert.Equal(2, player.Position.Frame);
        Assert.Equal(1, player.Anchor!.Anchor.Generation);
        Assert.Equal(0, player.Anchor.Anchor.Speed);
        player.Update(Paused, MiddleOf(2), EngineFramesPerSecond);
        Assert.Equal(7, player.Position.Frame);
    }

    [Fact]
    public void PlayFrom_OwnAnchorOfTheLastFrame_StartsAtPlay()
    {
        const double playTime = 0.01;
        using var player = OpenReady(Fixtures.ClipPath(Name));
        player.Update(Paused, 0, EngineFramesPerSecond);

        player.PlayFrom(player.Anchor!, Playing, playTime, EngineFramesPerSecond);

        Assert.Equal(0, player.Position.Frame);
        Assert.Equal(playTime, player.Anchor!.Anchor.Time);
        PlayerPolling.PlayFromUntilFrame(player, player.Anchor!, Playing, playTime + MiddleOf(5), 5);
        Assert.Equal(5, player.Position.Frame);
    }

    [Fact]
    public void PlayFrom_AnchorOfAnotherClip_ShowsTheOwnAnchor()
    {
        using var source = OpenReady(Fixtures.ClipPath(Name));
        using var player = OpenReady(Fixtures.ClipPath(Name));
        source.Update(Playing, 0, EngineFramesPerSecond);
        var other = source.Anchor! with { ClipKey = "other.mov:1" };

        PlayerPolling.PlayFromUntilFrame(player, other, Paused, MiddleOf(5), 0);

        Assert.Equal(0, player.Position.Frame);
    }

    [Fact]
    public void ClipKey_OneClipUnderTwoRoots_IsTheSame()
    {
        using var first = TempFolder.Create();
        using var second = TempFolder.Create();
        using var one = OpenReady(first.CopyOf(Name));
        using var two = OpenReady(second.CopyOf(Name));

        Assert.NotEqual(first.Path, second.Path);
        Assert.Equal(one.Anchor!.ClipKey, two.Anchor!.ClipKey);
        Assert.StartsWith("hap.mov:", one.Anchor.ClipKey);
    }

    [Fact]
    public void PlayFrom_AnchorOfAnotherPlayer_GivesItsAudioPosition()
    {
        using var source = OpenReady(Fixtures.ClipPath(Name));
        using var player = OpenReady(Fixtures.ClipPath(Name));
        source.Update(Playing, 0, EngineFramesPerSecond);

        player.PlayFrom(source.Anchor!, Paused, 0.1, EngineFramesPerSecond);

        var target = player.AudioRenderer!.Target!;
        Assert.Equal(4800, target.Position, 0);
        Assert.Equal(48000, target.Velocity);
    }

    [Fact]
    public void PlayFrom_LowerGeneration_ShowsTheRightFrame()
    {
        using var source = OpenReady(Fixtures.ClipPath(Name));
        using var player = OpenReady(Fixtures.ClipPath(Name));
        var seek = Paused with { SeekFrame = 7, DoSeek = true };
        player.Update(seek, 0, EngineFramesPerSecond);
        player.Update(Paused, 0, EngineFramesPerSecond);
        player.Update(seek, 0, EngineFramesPerSecond);
        PlayerPolling.UpdateUntilFrame(player, Paused, 0, 7);
        source.Update(Playing, 0, EngineFramesPerSecond);

        PlayerPolling.PlayFromUntilFrame(player, source.Anchor!, Paused, MiddleOf(3), 3);

        Assert.Equal(2, player.Anchor!.Anchor.Generation);
        Assert.Equal(0, source.Anchor!.Anchor.Generation);
        Assert.Equal(FixtureClip.DecodeDirectly(Name, 3), player.Frame!.Bytes.ToArray());
    }

    [Fact]
    public void PlayFrom_SameGenerationOtherPosition_ShowsTheRightFrame()
    {
        using var source = OpenReady(Fixtures.ClipPath(Name));
        using var player = OpenReady(Fixtures.ClipPath(Name));
        PlayerPolling.UpdateUntilFrame(player, Paused, MiddleOf(5), 0);
        source.Update(Playing, 0, EngineFramesPerSecond);
        PlayerPolling.PlayFromUntilFrame(player, source.Anchor!, Paused, MiddleOf(5), 5);

        PlayerPolling.UpdateUntilFrame(player, Paused, MiddleOf(5), 0);

        Assert.Equal(0, player.Position.Frame);
        Assert.Equal(FixtureClip.DecodeDirectly(Name, 0), player.Frame!.Bytes.ToArray());
    }

    // The clip key does not tell two opens of one file apart.
    [Fact]
    public void PlayFrom_AnchorOfAnEarlierOpenOfTheSameClip_PlaysFromIt()
    {
        var path = Fixtures.ClipPath(Name);
        using var player = OpenReady(path);
        player.Update(Playing, 0, EngineFramesPerSecond);
        var earlier = player.Anchor!;

        player.Open(path);
        PlayerPolling.UpdateUntilDone(player);

        PlayerPolling.PlayFromUntilFrame(player, earlier, Paused, MiddleOf(4), 4);
        Assert.Equal(0, player.Anchor!.Anchor.Speed);
    }

    [Fact]
    public void Anchor_NoClip_IsNull()
    {
        using var player = new ClipPlayer();
        player.Update(Paused, 0, EngineFramesPerSecond);

        Assert.Null(player.Anchor);
        player.Open(Fixtures.ClipPath(Name));
        PlayerPolling.UpdateUntilDone(player);
        Assert.NotNull(player.Anchor);
        player.Close();
        Assert.Null(player.Anchor);
    }

    [Fact]
    public void Anchor_NoChange_KeepsTheReference()
    {
        using var source = OpenReady(Fixtures.ClipPath(Name));
        using var player = OpenReady(Fixtures.ClipPath(Name));
        source.Update(Playing, 0, EngineFramesPerSecond);
        player.Update(Paused, 0, EngineFramesPerSecond);
        var first = player.Anchor;

        player.Update(Paused, 1, EngineFramesPerSecond);
        player.PlayFrom(source.Anchor!, Paused, 2, EngineFramesPerSecond);

        Assert.Same(first, player.Anchor);
    }

    // The time in the middle of frame k after a play at time 0.
    private static double MiddleOf(long frame) => (frame + 0.5) / 30;

    private static ClipPlayer OpenReady(string path)
    {
        var player = new ClipPlayer();
        player.Open(path);
        PlayerPolling.UpdateUntilDone(player);
        Assert.Equal(ClipStatus.Ready, player.State.Status);
        return player;
    }
}
