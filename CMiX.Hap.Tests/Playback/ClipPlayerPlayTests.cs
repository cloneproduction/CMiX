// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

// The hap fixture has 10 frames at 30 fps. Frame k shows from the time k / 30 after the play.
public class ClipPlayerPlayTests
{
    private const string Name = "hap";
    private const double FramesPerSecond = 30;

    private static Transport Paused => new();

    private static Transport Playing => new() { Playing = true };

    [Fact]
    public void Update_PlayingClip_ShowsTheFramesInOrderAsTheDirectDecodeGivesThem()
    {
        using var player = OpenReady(Fixtures.ClipPath(Name));
        player.Update(Playing, 0, PlayerPolling.EngineFramesPerSecond);

        for (long frame = 0; frame < 10; frame++)
        {
            PlayerPolling.UpdateUntilFrame(player, Playing, (frame + 0.5) / FramesPerSecond, frame);
            Assert.Equal(frame, player.Position.Frame);
            Assert.Equal(FixtureClip.DecodeDirectly(Name, frame), player.Frame!.Bytes.ToArray());
        }

        Assert.Equal(ClipStatus.Ready, player.State.Status);
        Assert.True(player.Statistics.FramesDecoded >= 10, player.Statistics.ToString());
        Assert.Equal(0, player.Statistics.FramesFailed);
    }

    [Fact]
    public void Update_Seek_KeepsTheBufferOfTheShownFrameUntilTheNextFrameShows()
    {
        using var player = OpenReady(Fixtures.ClipPath(Name));
        PlayerPolling.UpdateUntilFrame(player, Paused, 0, 0);
        var session = player.Session!;
        var pool = session.Reader.Pool;

        player.Update(Paused with { SeekFrame = 7, DoSeek = true }, 0, PlayerPolling.EngineFramesPerSecond);
        Polling.Until(() => session.Window.Contains(7), "the reader decodes frame 7");

        var shown = player.Frame!;
        var leasedOutsideTheWindow = 1;
        if (shown.Index == 7)
            leasedOutsideTheWindow = 0;
        Assert.Equal(session.Window.Count + leasedOutsideTheWindow, pool.RentedCount);
        Assert.Equal(FixtureClip.DecodeDirectly(Name, shown.Index), shown.Bytes.ToArray());

        PlayerPolling.UpdateUntilFrame(player, Paused, 0, 7);
        Assert.Equal(1, pool.RentedCount);
        Assert.Equal(FixtureClip.DecodeDirectly(Name, 7), player.Frame!.Bytes.ToArray());
    }

    [Fact]
    public void Dispose_PlayingClip_JoinsTheThreadReturnsTheBuffersAndClosesTheFile()
    {
        using var folder = TempFolder.Create();
        var path = folder.CopyOf(Name);
        var player = OpenReady(path);
        player.Update(Playing, 0, PlayerPolling.EngineFramesPerSecond);
        PlayerPolling.UpdateUntilFrame(player, Playing, 2.5 / FramesPerSecond, 2);
        var loop = player.Session!.Loop;
        var pool = player.Session.Reader.Pool;
        Assert.True(loop.IsRunning);

        player.Dispose();

        Assert.False(loop.IsRunning);
        Assert.Equal(0, pool.RentedCount);
        Assert.Equal(ClipStatus.Closed, player.State.Status);
        File.Delete(path);
        Assert.False(File.Exists(path));
    }

    [Theory]
    [InlineData("hap")]
    [InlineData("hap-noaudio")]
    public void Update_PausedClipWithNoChange_AllocatesNothing(string name)
    {
        using var player = OpenReady(Fixtures.ClipPath(name));
        var paused = new Transport { Playing = false };
        PlayerPolling.UpdateUntil(
            player, paused, 1, shown => shown.Frame != null && shown.Frame.Index == shown.Position.Frame,
            "the frame of the position shows");
        for (var update = 0; update < 100; update++)
            player.Update(paused, 1, PlayerPolling.EngineFramesPerSecond);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var update = 0; update < 100; update++)
            player.Update(paused, 1, PlayerPolling.EngineFramesPerSecond);

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void Open_SecondPathWhileOpen_ClosesTheFirstClipAndOpensTheSecond()
    {
        using var folder = TempFolder.Create();
        var first = folder.CopyOf(Name);
        var second = folder.CopyOf("hap-noaudio");
        using var player = OpenReady(first);
        PlayerPolling.UpdateUntilFrame(player, Paused, 0, 0);
        var loop = player.Session!.Loop;

        player.Open(second);

        Assert.Equal(ClipStatus.Opening, player.State.Status);
        Assert.Null(player.Frame);
        Polling.Until(() => !loop.IsRunning, "the reader thread of the first clip ends");
        Polling.Until(() => TempFolder.TryDelete(first), "the first clip closes its file");
        PlayerPolling.UpdateUntilFrame(player, Paused, 0, 0);
        Assert.False(player.State.Info!.HasAudio);
        Assert.Equal(FixtureClip.DecodeDirectly("hap-noaudio", 0), player.Frame!.Bytes.ToArray());
    }

    [Fact]
    public void Open_TwiceQuickly_TakesTheSecondClipAndClosesTheFirstFile()
    {
        using var folder = TempFolder.Create();
        var first = folder.CopyOf(Name);
        var second = folder.CopyOf("hap-noaudio");
        using var player = new ClipPlayer();

        player.Open(first);
        player.Open(second);
        PlayerPolling.UpdateUntilDone(player);

        Assert.Equal(ClipStatus.Ready, player.State.Status);
        Assert.False(player.State.Info!.HasAudio);
        Polling.Until(() => TempFolder.TryDelete(first), "the dropped clip closes its file");
    }

    private static ClipPlayer OpenReady(string path)
    {
        var player = new ClipPlayer();
        player.Open(path);
        PlayerPolling.UpdateUntilDone(player);
        Assert.Equal(ClipStatus.Ready, player.State.Status);
        return player;
    }
}
