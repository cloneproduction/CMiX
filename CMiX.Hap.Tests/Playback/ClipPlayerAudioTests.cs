// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

// The hap fixture has 10 frames at 30 fps and 16000 audio frames at 48 kHz.
public class ClipPlayerAudioTests
{
    private const string Name = "hap";

    private static Transport Playing => new() { Playing = true };

    [Fact]
    public void Update_PlayingClip_PublishesTheClockPositionInAudioFrames()
    {
        using var player = OpenReady(Name);
        player.Volume = 0.5f;
        player.AudioOffsetMilliseconds = 20;

        player.Update(Playing, 0, PlayerPolling.EngineFramesPerSecond);
        player.Update(Playing, 0.1, PlayerPolling.EngineFramesPerSecond);

        var target = player.AudioRenderer!.Target!;
        Assert.Equal(4800, target.Position, 0);
        Assert.Equal(48000, target.Velocity);
        Assert.Equal(0.5f, target.Volume);
        Assert.Equal(0.02, target.OffsetSeconds, 9);
    }

    [Theory]
    [InlineData(false, 1, PlayMode.Loop)]
    [InlineData(true, 0, PlayMode.Loop)]
    [InlineData(true, 1, PlayMode.PlayOnceAndHold)]
    public void Update_PausedSpeed0OrEnded_PublishesNoMotion(bool playing, double speed, PlayMode mode)
    {
        using var player = OpenReady(Name);
        var transport = new Transport { Playing = playing, Speed = speed, PlayMode = mode };

        player.Update(transport, 0, PlayerPolling.EngineFramesPerSecond);
        player.Update(transport, 1, PlayerPolling.EngineFramesPerSecond);

        Assert.Equal(0, player.AudioRenderer!.Target!.Velocity);
    }

    [Fact]
    public void Update_PlayingClip_TheReaderThreadFillsTheRingAndTheRendererPlays()
    {
        using var player = OpenReady(Name);
        player.Update(Playing, 0, PlayerPolling.EngineFramesPerSecond);
        var renderer = player.AudioRenderer!;
        var output = new float[480 * 2];

        Polling.Until(() =>
        {
            player.Update(Playing, 0.1, PlayerPolling.EngineFramesPerSecond);
            renderer.Read(output, 480, 48000, 2);
            return output.Any(sample => Math.Abs(sample) > 0.05f);
        }, "the renderer plays the audio of the ring");
    }

    [Fact]
    public void AudioRenderer_ClipWithNoAudio_IsNull()
    {
        using var player = OpenReady("hap-noaudio");

        Assert.Null(player.AudioRenderer);
    }

    [Theory]
    [InlineData(2f, 1f)]
    [InlineData(-1f, 0f)]
    [InlineData(float.NaN, 0f)]
    public void Volume_OutsideTheRange_IsClamped(float value, float expected)
    {
        using var player = new ClipPlayer();

        player.Volume = value;

        Assert.Equal(expected, player.Volume);
    }

    private static ClipPlayer OpenReady(string name)
    {
        var player = new ClipPlayer();
        player.Open(Fixtures.ClipPath(name));
        PlayerPolling.UpdateUntilDone(player);
        Assert.Equal(ClipStatus.Ready, player.State.Status);
        return player;
    }
}
