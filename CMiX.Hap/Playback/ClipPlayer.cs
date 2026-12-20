// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Immutable;
using CMiX.Hap.Audio;

namespace CMiX.Hap.Playback;

// Plays one clip: the one type that the node uses. Every member runs on the main thread.
// Open starts the open task. Each Update takes the opened clip, moves the playhead, asks the reader thread for the
// next frames and shows the frame that ShownFrame chooses.
// Each Update also publishes the clock position to the audio renderer of the clip.
public sealed class ClipPlayer : IDisposable
{
    private readonly TimeProvider time;
    private readonly ShownFrame shown;
    private readonly FrameBufferStore frameBuffers;
    private Task<ClipOpeningResult>? opening;
    private ClipSession? session;
    private ClipState state;
    private PlayheadPosition position;
    private double audioPosition;
    private ReaderRequest? lastRequest;
    private float volume = 1;

    public ClipPlayer()
        : this(TimeProvider.System)
    {
    }

    // The time provider stamps the clock position for the audio thread.
    public ClipPlayer(TimeProvider time)
    {
        this.time = time;
        shown = new ShownFrame();
        frameBuffers = new FrameBufferStore(ReadAheadRules.BufferCountOf(ReadAheadRules.WindowSize));
        state = ClipState.Closed();
        position = NoPosition;
    }

    public ClipState State => Volatile.Read(ref state);

    public PlayheadPosition Position => position;

    // The frame to upload. Null when no clip is open, before the first decoded frame and after the end in
    // PlayOnceAndEject. A new reference means a new frame.
    public ClipFrame? Frame => shown.Frame;

    public PlaybackStatistics Statistics
    {
        get
        {
            if (session == null)
                return new PlaybackStatistics(0, 0, shown.LateCount, 0);
            var report = session.Loop.Report;
            return new PlaybackStatistics(report.FramesDecoded, report.FramesFailed, shown.LateCount, report.LastDecodeMilliseconds);
        }
    }

    // The gain of the audio, from 0 to 1. NaN gives 0. The next Update publishes it.
    public float Volume
    {
        get => volume;
        set => volume = ClampVolume(value);
    }

    // The audio plays the clock position of this many milliseconds before the time of its buffer.
    public double AudioOffsetMilliseconds { get; set; }

    internal ClipSession? Session => session;

    // The renderer that the audio thread reads. Null when no clip with audio is open.
    internal AudioRenderer? AudioRenderer => session?.Audio?.Renderer;

    private static PlayheadPosition NoPosition => new(PlayheadPosition.NoFrame, 0, 0, false);

    // Closes the clip that is open or opening, then opens the clip of the path on a pool task.
    public void Open(string path) => Open(ClipOpening.Start(path, frameBuffers, time));

    // Closes the clip that is open or opening. An Update takes the clip of the open task when the task ends.
    internal void Open(Task<ClipOpeningResult> task)
    {
        Close();
        opening = task;
        Publish(ClipState.Opening());
    }

    // Does not wait for the reader thread: a pool task ends the thread, gives the buffers back and closes the file.
    public void Close()
    {
        DropOpening();
        var closed = TakeSession();
        if (closed != null)
            Task.Run(closed.Dispose);
        Publish(ClipState.Closed());
    }

    // Time is in seconds of the shared clock. The engine frame rate gives the times of the next updates, so the reader
    // reads the frames that they show.
    public void Update(Transport transport, double time, double engineFramesPerSecond)
    {
        TakeOpenedClip();
        if (session == null)
            return;
        var report = session.Loop.Report;
        if (report.HasError)
        {
            TakeSession()?.Dispose();
            Publish(ClipState.Failed(report.ErrorMessage));
            return;
        }
        if (session.TryTellFirstFailure(report, State, out var told))
            Publish(told);
        position = session.Playhead.Update(transport, time);
        audioPosition = AudioPositionOf(session, transport.PlayMode, time);
        shown.Choose(session, position, transport, engineFramesPerSecond);
        RequestFrames(session, transport, time, engineFramesPerSecond);
        PublishAudio(session, transport);
    }

    // Waits until the reader thread ends and the file is closed.
    public void Dispose()
    {
        DropOpening();
        TakeSession()?.Dispose();
        Publish(ClipState.Closed());
    }

    private void TakeOpenedClip()
    {
        if (opening == null || !opening.IsCompleted)
            return;
        var task = opening;
        opening = null;
        if (task.Exception != null)
        {
            Publish(ClipState.Failed($"The file cannot be opened: {task.Exception.GetBaseException().Message}"));
            return;
        }
        Publish(task.Result.State);
        session = task.Result.Session;
        session?.Loop.Start();
    }

    // The result of a dropped open task is disposed when the task ends.
    private void DropOpening()
    {
        if (opening == null)
            return;
        opening.ContinueWith(DisposeSessionOf, TaskScheduler.Default);
        opening = null;
    }

    // Gives the open session, or null, and forgets it. The caller disposes it.
    private ClipSession? TakeSession()
    {
        var taken = session;
        session = null;
        shown.Clear();
        lastRequest = null;
        position = NoPosition;
        audioPosition = 0;
        return taken;
    }

    // The reader thread wakes only when the request changes.
    private void RequestFrames(ClipSession open, Transport transport, double time, double engineFramesPerSecond)
    {
        Span<long> ahead = stackalloc long[ReadAheadRules.WindowSize];
        var count = open.Playhead.FramesAhead(transport.PlayMode, time, engineFramesPerSecond, ahead);
        var generation = open.Playhead.Anchor.Generation;
        var pcmFrame = (long)Math.Floor(audioPosition);
        var frames = ahead[..count];
        if (lastRequest != null && lastRequest.Holds(frames, position.AudioDirection, transport.PlayMode, generation, pcmFrame))
            return;
        lastRequest = new ReaderRequest(
            ImmutableArray.Create(frames), position.AudioDirection, transport.PlayMode, generation, pcmFrame);
        open.Loop.Request(lastRequest);
    }

    private void PublishAudio(ClipSession open, Transport transport)
    {
        if (open.Audio == null)
            return;
        var velocity = position.AudioDirection * transport.Speed * open.Audio.Format.SampleRate;
        var offsetSeconds = AudioOffsetMilliseconds / 1000;
        var generation = open.Playhead.Anchor.Generation;
        var cycle = AudioCycleRules.Of(
            transport.PlayMode, open.Playhead.TotalTicks, open.Playhead.Timescale, open.Audio.Format.SampleRate);
        open.Audio.Renderer.Publish(cycle, generation, audioPosition, velocity, volume, offsetSeconds);
    }

    // The position of the playhead in clip audio frames, moved by the start delays of the tracks. No audio gives 0.
    // It comes from the time, not from the whole media ticks of the position: a track with few ticks per second
    // gives a smooth audio position.
    private static double AudioPositionOf(ClipSession open, PlayMode mode, double time)
    {
        if (open.Audio == null)
            return 0;
        var frames = open.Playhead.MediaSecondsAt(mode, time) * open.Audio.Format.SampleRate;
        return frames + open.Audio.ShiftPcmFrames;
    }

    private void Publish(ClipState next) => Volatile.Write(ref state, next);

    private static float ClampVolume(float value)
    {
        if (float.IsNaN(value))
            return 0;
        return Math.Clamp(value, 0f, 1f);
    }

    private static void DisposeSessionOf(Task<ClipOpeningResult> task)
    {
        if (task.IsCompletedSuccessfully)
            task.Result.Session?.Dispose();
    }
}
