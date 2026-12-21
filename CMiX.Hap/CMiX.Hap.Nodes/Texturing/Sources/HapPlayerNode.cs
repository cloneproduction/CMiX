// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Playback;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Graphics;
using VL.Core;
using VL.Core.Import;
using VL.Lib.Animation;
using VL.Lib.Basics.Audio;
using VL.Lib.Basics.Resources;
using VL.Stride;
using VL.Stride.Engine;

namespace CMiX.Engine.Texturing.Sources;

/// <summary>
/// Plays a HAP clip on the shared clock and outputs the frame of the playhead as one RGBA texture,
/// and the PCM audio of the clip on the pin Audio, an audio source of VL.Core.
/// </summary>
[ProcessNode(Name = "HapPlayer")]
public sealed class HapPlayerNode : IDisposable
{
    private const double FrameRateSmoothing = 0.1;

    private readonly IResourceHandle<Game> gameHandle;
    private readonly IResourceHandle<GraphicsContext> contextHandle;
    private readonly IFrameClock frameClock;
    private readonly ILogger logger;
    private readonly ClipPlayer player;
    private readonly HapTexture planes;
    private readonly HapToRgba toRgba;
    private readonly ClipAudioSource audioSource;
    private Texture? texture;
    private string loggedMessage = string.Empty;
    private bool lastOpen;
    private bool lastClose;
    private double engineFramesPerSecond = 60;
    private Transport transport = new();
    private float transportSpeed = 1;

    public HapPlayerNode(NodeContext nodeContext)
    {
        gameHandle = nodeContext.GetGameHandle();
        contextHandle = nodeContext.GetGraphicsContextHandle();
        frameClock = nodeContext.AppHost.Services.GetRequiredService<IFrameClock>();
        logger = nodeContext.GetLogger();
        player = new ClipPlayer();
        planes = new HapTexture();
        toRgba = new HapToRgba(logger);
        audioSource = new ClipAudioSource();
    }

    /// <summary>
    /// Opens the clip of Path at Open, closes it at Close, and shows the frame of Time.
    /// </summary>
    /// <param name="time">The seconds of the shared clock. Every peer gives the same Time.</param>
    /// <param name="speed">1 is the normal speed. 0 holds the frame. The maximum is 10.</param>
    /// <param name="changeTime">The Time of the last change of the transport pins. Every peer that gives it anchors the
    /// change at the same time. NaN (the default, not connected) anchors a change at the Time of the update.</param>
    /// <param name="volume">The gain of the audio, from 0 to 1.</param>
    /// <param name="audioOffset">The audio plays the clock position of this many milliseconds earlier.</param>
    /// <param name="audio">The PCM audio of the clip as an audio source of VL.Core. Connect it to an audio output.</param>
    public void Update(
        out Texture? texture,
        out IAudioSource audio,
        out ClipStatus status,
        out string message,
        out bool ended,
        out int currentFrame,
        out int frameCount,
        out float framerate,
        out float duration,
        out Int2 size,
        out HapType type,
        VL.Lib.IO.Path? path = null,
        bool open = false,
        bool close = false,
        double time = 0,
        bool playing = true,
        PlayDirection direction = PlayDirection.Forward,
        PlayMode playMode = PlayMode.Loop,
        float speed = 1,
        int seekFrame = 0,
        bool doSeek = false,
        double changeTime = double.NaN,
        float volume = 1,
        float audioOffset = 0)
    {
        OpenOrClose(path?.ToString() ?? string.Empty, open, close);
        var transport = TransportOf(playing, direction, playMode, speed, seekFrame, doSeek, ChangeTimeOf(changeTime));
        player.Volume = volume;
        player.AudioOffsetMilliseconds = audioOffset;
        player.Update(transport, time, EngineFramesPerSecond());
        audioSource.Play(player.AudioRenderer);
        UpdateTexture(StateWithPass(player.State));
        var state = StateWithPass(player.State);
        LogMessage(state);

        texture = this.texture;
        audio = audioSource;
        status = state.Status;
        message = state.Message;
        ended = player.Position.Ended;
        currentFrame = CurrentFrame();
        WriteInfo(state.Info, out frameCount, out framerate, out duration, out size, out type);
    }

    public void Dispose()
    {
        audioSource.Play(null);
        player.Dispose();
        toRgba.Dispose();
        planes.Dispose();
        contextHandle.Dispose();
        gameHandle.Dispose();
    }

    private void OpenOrClose(string path, bool open, bool close)
    {
        if (close && !lastClose)
            player.Close();
        else if (open && !lastOpen)
        {
            player.Open(path);
            toRgba.ClearFailure();
        }
        lastOpen = open;
        lastClose = close;
    }

    // Makes a new Transport only when a pin changes, so a frame with no change allocates nothing.
    // Equals is true for two NaN speeds: a Speed pin that gives NaN is no change.
    private Transport TransportOf(bool playing, PlayDirection direction, PlayMode playMode, float speed, int seekFrame,
        bool doSeek, double? changeTime)
    {
        if (transport.Playing == playing && transport.Direction == direction && transport.PlayMode == playMode
            && transportSpeed.Equals(speed) && transport.SeekFrame == seekFrame && transport.DoSeek == doSeek
            && transport.ChangeTime == changeTime)
            return transport;
        transport = new Transport
        {
            Playing = playing,
            Direction = direction,
            PlayMode = playMode,
            Speed = speed,
            SeekFrame = seekFrame,
            DoSeek = doSeek,
            ChangeTime = changeTime,
        };
        transportSpeed = speed;
        return transport;
    }

    // A pin that is not connected gives NaN: the transport has no change time.
    private static double? ChangeTimeOf(double changeTime)
    {
        if (double.IsNaN(changeTime))
            return null;
        return changeTime;
    }

    // The engine frame rate comes from the frame clock of vvvv, smoothed over about ten frames.
    private double EngineFramesPerSecond()
    {
        var seconds = frameClock.TimeDifference;
        if (seconds > 0)
            engineFramesPerSecond += (1 / seconds - engineFramesPerSecond) * FrameRateSmoothing;
        return engineFramesPerSecond;
    }

    // At a new Path, the old texture stays until the first frame of the new clip is on the GPU.
    // A failed shader pass is an error state: no frame goes to the GPU after it.
    private void UpdateTexture(ClipState state)
    {
        if (state.Status is ClipStatus.Closed or ClipStatus.Error)
        {
            planes.ForgetFrame();
            texture = null;
            return;
        }
        if (state.Status == ClipStatus.Ready && !player.Position.HasFrame)
        {
            texture = null;
            return;
        }
        var frame = player.Frame;
        var game = gameHandle.Resource;
        var commandList = contextHandle.Resource?.CommandList;
        var scheduler = game?.Services.GetService<SchedulerSystem>();
        if (frame == null || game == null || commandList == null || scheduler == null)
            return;
        if (planes.Upload(frame, game.GraphicsDevice, commandList))
            texture = toRgba.Render(planes, game, scheduler);
    }

    // A failed shader pass is an error of the node. The facts of the clip stay.
    private ClipState StateWithPass(ClipState state)
    {
        if (toRgba.FailureMessage.Length == 0)
            return state;
        return state with { Status = ClipStatus.Error, Message = toRgba.FailureMessage };
    }

    private void LogMessage(ClipState state)
    {
        if (state.Message == loggedMessage)
            return;
        loggedMessage = state.Message;
        if (state.Message.Length == 0)
            return;
        if (state.Status == ClipStatus.Error)
            logger.LogError("HapPlayer: {Message}", state.Message);
        else
            logger.LogWarning("HapPlayer: {Message}", state.Message);
    }

    private int CurrentFrame()
    {
        var position = player.Position;
        if (!position.HasFrame)
            return -1;
        return (int)position.Frame;
    }

    private static void WriteInfo(ClipInfo? info, out int frameCount, out float framerate, out float duration,
        out Int2 size, out HapType type)
    {
        if (info == null)
        {
            frameCount = 0;
            framerate = 0;
            duration = 0;
            size = Int2.Zero;
            type = HapType.Hap;
            return;
        }
        frameCount = (int)info.FrameCount;
        framerate = (float)info.FramesPerSecond;
        duration = (float)info.DurationSeconds;
        size = new Int2(info.Width, info.Height);
        type = info.Type;
    }
}
