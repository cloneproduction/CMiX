// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Immutable;
using CMiX.Hap.Audio;

namespace CMiX.Hap.Playback;

// Plays one clip: the one type that the node uses. Every member runs on the main thread.
// Open starts the open task. Each Update takes the opened clip, moves the playhead, asks the reader thread for the
// next frames and shows the decoded frame of the position. When that frame is not decoded yet, Frame shows the nearest
// decoded frame before it in play order, or keeps the last one.
// Each Update also publishes the clock position to the audio renderer of the clip.
public sealed class ClipPlayer : IDisposable
{
    private readonly TimeProvider time;
    private Task<ClipOpeningResult>? opening;
    private ClipSession? session;
    private ClipState state;
    private PlayheadPosition position;
    private ClipFrame? frame;
    private long frameGeneration;
    private ReaderRequest? lastRequest;
    private long framesLate;
    private float volume = 1;

    public ClipPlayer()
        : this(TimeProvider.System)
    {
    }

    // The time provider stamps the clock position for the audio thread.
    public ClipPlayer(TimeProvider time)
    {
        this.time = time;
        state = ClipState.Closed();
        position = NoPosition;
    }

    public ClipState State => Volatile.Read(ref state);

    public PlayheadPosition Position => position;

    // The frame to upload. Null when no clip is open, before the first decoded frame and after the end in
    // PlayOnceAndEject. A new reference means a new frame.
    public ClipFrame? Frame => frame;

    public PlaybackStatistics Statistics
    {
        get
        {
            if (session == null)
                return new PlaybackStatistics(0, 0, framesLate, 0);
            var report = session.Loop.Report;
            return new PlaybackStatistics(report.FramesDecoded, report.FramesFailed, framesLate, report.LastDecodeMilliseconds);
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
    public void Open(string path)
    {
        Close();
        opening = ClipOpening.Start(path, ReadAheadRules.WindowSize, time);
        Publish(ClipState.Opening());
    }

    public void Close()
    {
        DropOpening();
        CloseSession();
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
            CloseSession();
            Publish(ClipState.Failed(report.ErrorMessage));
            return;
        }
        if (session.TryTellFirstFailure(report, State, out var told))
            Publish(told);
        position = session.Playhead.Update(transport, time);
        ShowFrame(session, transport, engineFramesPerSecond);
        RequestFrames(session, transport, time, engineFramesPerSecond);
        PublishAudio(session, transport);
    }

    public void Dispose() => Close();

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

    private void CloseSession()
    {
        frame = null;
        lastRequest = null;
        framesLate = 0;
        position = NoPosition;
        session?.Dispose();
        session = null;
    }

    // The reader thread wakes only when the request changes.
    private void RequestFrames(ClipSession open, Transport transport, double time, double engineFramesPerSecond)
    {
        Span<long> ahead = stackalloc long[ReadAheadRules.WindowSize];
        var count = open.Playhead.FramesAhead(transport.PlayMode, time, engineFramesPerSecond, ahead);
        var generation = open.Playhead.Anchor.Generation;
        var audioFrame = (long)Math.Floor(AudioPositionOf(open));
        var wanted = new ReaderRequest(
            ImmutableArray.Create(ahead[..count]), position.AudioDirection, transport.PlayMode, generation, audioFrame);
        if (wanted == lastRequest)
            return;
        lastRequest = wanted;
        open.Loop.Request(wanted);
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
        open.Audio.Renderer.Publish(cycle, generation, AudioPositionOf(open), velocity, volume, offsetSeconds);
    }

    // The position of the playhead in clip audio frames, moved by the start delays of the tracks. No audio gives 0.
    private double AudioPositionOf(ClipSession open)
    {
        if (open.Audio == null)
            return 0;
        var frames = (double)position.MediaTicks * open.Audio.Format.SampleRate / open.Playhead.Timescale;
        return frames + open.Audio.ShiftFrames;
    }

    // Shows the frame of the position, else the nearest decoded frame before it in play order, but never a frame
    // before the shown frame. After a jump to a new generation, it shows the last decoded frame of an older generation
    // when that generation is newer than the shown one, else it keeps the last frame.
    // The window still holds the frames of the last request here, so the frames of the gaps are there.
    private void ShowFrame(ClipSession open, Transport transport, double engineFramesPerSecond)
    {
        if (!position.HasFrame)
        {
            open.Window.ReleaseLease();
            frame = null;
            return;
        }
        var generation = open.Playhead.Anchor.Generation;
        if (IsShown(position.Frame, generation))
            return;
        var step = ReadAheadRules.StepOf(transport.Speed, open.Info.FramesPerSecond, engineFramesPerSecond);
        Span<long> candidates = stackalloc long[ReadAheadRules.BehindCountOf(step)];
        var count = ReadAheadRules.FramesBehind(
            position.Frame, position.AudioDirection, transport.PlayMode, open.Reader.FrameCount, candidates);
        var newer = CandidatesAfterTheShownFrame(candidates[..count], generation);
        if (!open.Window.TryLeaseFirst(newer, generation, out var decoded)
            && !open.Window.TryLeaseNewestBefore(generation, out decoded))
        {
            framesLate++;
            return;
        }
        if (decoded.Frame != position.Frame)
            framesLate++;
        frame = new ClipFrame(decoded.Frame, decoded.Layout, decoded.Bytes);
        frameGeneration = decoded.Generation;
    }

    private bool IsShown(long index, long generation)
    {
        return frame != null && frame.Index == index && frameGeneration == generation;
    }

    // The candidates up to the shown frame, which is not included, so the picture never goes back in play order.
    private ReadOnlySpan<long> CandidatesAfterTheShownFrame(ReadOnlySpan<long> candidates, long generation)
    {
        for (var index = 0; index < candidates.Length; index++)
        {
            if (IsShown(candidates[index], generation))
                return candidates[..index];
        }
        return candidates;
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
