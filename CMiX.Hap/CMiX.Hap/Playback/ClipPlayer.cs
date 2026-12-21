// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using CMiX.Hap.Audio;

namespace CMiX.Hap.Playback;

// Plays one clip: the one type that the node uses. Every member runs on the main thread.
// Open starts the open task. Each Update takes the opened clip, moves the playhead of the pins and the shown playhead,
// asks the reader thread for the next frames and shows the frame that ShownFrame chooses.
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
    private PlaybackAnchor? anchor;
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

    // The anchor of the transport pins. Null when no clip is open. A new reference means a change.
    public PlaybackAnchor? Anchor => anchor;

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
        if (!HasOpenClip())
            return;
        UpdatePins(session, transport, time);
        Show(session, anchor, time, engineFramesPerSecond);
    }

    // As Update, but shows and plays from the given anchor when its clip key is the key of the open clip.
    public void PlayFrom(PlaybackAnchor given, Transport transport, double time, double engineFramesPerSecond)
    {
        if (!HasOpenClip())
            return;
        UpdatePins(session, transport, time);
        if (given.ClipKey == session.ClipKey)
            Show(session, given, time, engineFramesPerSecond);
        else
            Show(session, anchor, time, engineFramesPerSecond);
    }

    // Waits until the reader thread ends and the file is closed.
    public void Dispose()
    {
        DropOpening();
        TakeSession()?.Dispose();
        Publish(ClipState.Closed());
    }

    // Takes the clip of the open task and closes a clip that failed. False when no clip plays.
    [MemberNotNullWhen(true, nameof(session))]
    private bool HasOpenClip()
    {
        TakeOpenedClip();
        if (session == null)
            return false;
        var report = session.Loop.Report;
        if (report.HasError)
        {
            TakeSession()?.Dispose();
            Publish(ClipState.Failed(report.ErrorMessage));
            return false;
        }
        if (session.TryTellFirstFailure(report, State, out var told))
            Publish(told);
        return true;
    }

    // Moves the playhead of the pins. Makes a new anchor only when a part of it changes.
    [MemberNotNull(nameof(anchor))]
    private void UpdatePins(ClipSession open, Transport transport, double time)
    {
        open.Playhead.Update(transport, time);
        var pins = open.Playhead.Anchor;
        if (anchor == null || anchor.Anchor != pins || anchor.PlayMode != transport.PlayMode || anchor.Speed != transport.Speed)
            anchor = new PlaybackAnchor(open.ClipKey, pins, transport.PlayMode, transport.Speed);
    }

    private void Show(ClipSession open, PlaybackAnchor from, double time, double engineFramesPerSecond)
    {
        position = open.ShownPlayhead.PlayFrom(from.Anchor, from.PlayMode, time);
        audioPosition = open.AudioPositionAt(from.PlayMode, time);
        shown.Choose(open, position, from.PlayMode, from.Speed, engineFramesPerSecond);
        RequestFrames(open, from.PlayMode, time, engineFramesPerSecond);
        PublishAudio(open, from.PlayMode, from.Speed);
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
        anchor = null;
        audioPosition = 0;
        return taken;
    }

    // The reader thread wakes only when the request changes.
    private void RequestFrames(ClipSession open, PlayMode mode, double time, double engineFramesPerSecond)
    {
        Span<long> ahead = stackalloc long[ReadAheadRules.WindowSize];
        var count = open.ShownPlayhead.FramesAhead(mode, time, engineFramesPerSecond, ahead);
        var generation = open.ShownPlayhead.Anchor.Generation;
        var pcmFrame = (long)Math.Floor(audioPosition);
        var frames = ahead[..count];
        if (lastRequest != null && lastRequest.Holds(frames, position.AudioDirection, mode, generation, pcmFrame))
            return;
        lastRequest = new ReaderRequest(
            ImmutableArray.Create(frames), position.AudioDirection, mode, generation, pcmFrame);
        open.Loop.Request(lastRequest);
    }

    private void PublishAudio(ClipSession open, PlayMode mode, double speed)
    {
        if (open.Audio == null)
            return;
        var velocity = position.AudioDirection * speed * open.Audio.Format.SampleRate;
        var offsetSeconds = AudioOffsetMilliseconds / 1000;
        var generation = open.ShownPlayhead.Anchor.Generation;
        var cycle = AudioCycleRules.Of(
            mode, open.ShownPlayhead.TotalTicks, open.ShownPlayhead.Timescale, open.Audio.Format.SampleRate);
        open.Audio.Renderer.Publish(cycle, generation, audioPosition, velocity, volume, offsetSeconds);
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
