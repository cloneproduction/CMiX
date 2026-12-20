// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Mov;
using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

// An empty first edit of 0.5 s at the movie timescale 600 delays one track. The picture starts at frame 0 and the
// sound moves by the video delay minus the audio delay: 24000 frames at 48 kHz.
public class ClipPlayerStartDelayTests
{
    private static readonly EditEntry[] DelayedEdits = [new EditEntry(300, -1, 1), new EditEntry(600, 0, 1)];

    private static Transport Playing => new() { Playing = true };

    [Fact]
    public void Update_VideoWithAnEmptyEdit_MovesTheSoundForward()
    {
        using var folder = TempFolder.Create();
        var builder = new MovBuilder { AudioFrameCount = 48000, VideoEdits = DelayedEdits };

        using var player = PlayedFor(folder.Write("video-delay.mov", builder.Build()), 0.1);

        Assert.Equal(4800 + 24000, player.AudioRenderer!.Target!.Position, 3);
    }

    [Fact]
    public void Update_AudioWithAnEmptyEdit_MovesTheSoundBack()
    {
        using var folder = TempFolder.Create();
        var builder = new MovBuilder { AudioFrameCount = 48000, AudioEdits = DelayedEdits };

        using var player = PlayedFor(folder.Write("audio-delay.mov", builder.Build()), 0.1);

        Assert.Equal(4800 - 24000, player.AudioRenderer!.Target!.Position, 3);
    }

    [Fact]
    public void Update_NoEmptyEdit_KeepsTheSoundAtThePicture()
    {
        using var folder = TempFolder.Create();
        var builder = new MovBuilder { AudioFrameCount = 48000 };

        using var player = PlayedFor(folder.Write("no-delay.mov", builder.Build()), 0.1);

        Assert.Equal(4800, player.AudioRenderer!.Target!.Position, 3);
    }

    private static ClipPlayer PlayedFor(string path, double seconds)
    {
        var player = new ClipPlayer();
        player.Open(path);
        PlayerPolling.UpdateUntilDone(player);
        Assert.Equal(ClipStatus.Ready, player.State.Status);
        player.Update(Playing, 0, PlayerPolling.EngineFramesPerSecond);
        player.Update(Playing, seconds, PlayerPolling.EngineFramesPerSecond);
        return player;
    }
}
