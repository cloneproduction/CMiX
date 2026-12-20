// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// Plays one clip: the one type that the node uses. Every member runs on the main thread.
// Open starts the open task. Each Update takes the opened clip, moves the playhead, asks the reader thread for the
// next frames and shows the decoded frame of the position. When that frame is not decoded yet, Frame keeps the last one.
public sealed class ClipPlayer : IDisposable
{
    private Task<ClipOpeningResult>? opening;
    private ClipSession? session;
    private ClipState state;
    private PlayheadPosition position;
    private ClipFrame? frame;
    private ReaderRequest? lastRequest;
    private long framesLate;

    public ClipPlayer()
    {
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

    internal ClipSession? Session => session;

    private static PlayheadPosition NoPosition => new(PlayheadPosition.NoFrame, 0, 0, false);

    // Closes the clip that is open or opening, then opens the clip of the path on a pool task.
    public void Open(string path)
    {
        Close();
        opening = ClipOpening.Start(path, ReadAheadRules.DefaultWindowSize);
        Publish(ClipState.Opening());
    }

    public void Close()
    {
        DropOpening();
        CloseSession();
        Publish(ClipState.Closed());
    }

    // Time is in seconds of the shared clock. The engine frame rate sets the step of the read-ahead at a high speed.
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
        position = session.Playhead.Update(transport, time);
        RequestFrames(session, transport, engineFramesPerSecond);
        ShowFrame(session);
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
    private void RequestFrames(ClipSession open, Transport transport, double engineFramesPerSecond)
    {
        var step = ReadAheadRules.StepOf(transport.Speed, open.Info.FramesPerSecond, engineFramesPerSecond);
        var generation = open.Playhead.Anchor.Generation;
        var wanted = new ReaderRequest(position.Frame, position.AudioDirection, step, transport.PlayMode, generation);
        if (wanted == lastRequest)
            return;
        lastRequest = wanted;
        open.Loop.Request(wanted);
    }

    private void ShowFrame(ClipSession open)
    {
        if (!position.HasFrame)
        {
            open.Window.ReleaseLease();
            frame = null;
            return;
        }
        if (frame != null && frame.Index == position.Frame)
            return;
        if (!open.Window.TryLease(position.Frame, out var decoded))
        {
            framesLate++;
            return;
        }
        frame = new ClipFrame(decoded.Frame, decoded.Layout, decoded.Bytes);
    }

    private void Publish(ClipState next) => Volatile.Write(ref state, next);

    private static void DisposeSessionOf(Task<ClipOpeningResult> task)
    {
        if (task.IsCompletedSuccessfully)
            task.Result.Session?.Dispose();
    }
}
