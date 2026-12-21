// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;

namespace CMiX.Hap.Playback;

// One open clip and the parts that it owns: the file, the reader with its window and pool, the reader thread,
// the two playheads and the audio parts. Audio is null for a clip with no audio that plays.
// Dispose stops and joins the reader thread, gives the frame buffers back to the pool and to the store of the player,
// then closes the file.
internal sealed class ClipSession : IDisposable
{
    private readonly ClipFile file;
    private bool disposed;
    private bool failureTold;

    public ClipSession(
        ClipFile file, ClipReader reader, ReaderLoop loop, Playhead playhead, Playhead shownPlayhead, string clipKey,
        ClipInfo info, ClipAudio? audio)
    {
        this.file = file;
        Reader = reader;
        Loop = loop;
        Playhead = playhead;
        ShownPlayhead = shownPlayhead;
        ClipKey = clipKey;
        Info = info;
        Audio = audio;
    }

    public ClipReader Reader { get; }

    public ReaderLoop Loop { get; }

    // The playhead of the transport pins.
    public Playhead Playhead { get; }

    // The playhead of the frames, the read-ahead and the audio. It gets PlayFrom only.
    public Playhead ShownPlayhead { get; }

    // The file name and the length in media ticks. The same clip under another folder has the same key.
    public string ClipKey { get; }

    public ClipInfo Info { get; }

    public ClipAudio? Audio { get; }

    public FrameWindow Window => Reader.Window;

    // The position of the shown playhead in clip audio frames, moved by the start delays of the tracks. No audio gives 0.
    // It comes from the time, not from the whole media ticks of the position: a track with few ticks per second
    // gives a smooth audio position.
    public double AudioPositionAt(PlayMode mode, double time)
    {
        if (Audio == null)
            return 0;
        var frames = ShownPlayhead.MediaSecondsAt(mode, time) * Audio.Format.SampleRate;
        return frames + Audio.ShiftPcmFrames;
    }

    // Gives the state that tells the first frame that failed, once in the life of the clip. A state that is not Ready
    // keeps its message. Main thread only.
    public bool TryTellFirstFailure(ReaderReport report, ClipState state, [NotNullWhen(true)] out ClipState? told)
    {
        told = null;
        if (failureTold || report.FirstFailure == null || state.Status != ClipStatus.Ready)
            return false;
        failureTold = true;
        told = state.WithDamagedFrame(report.FirstFailure.Frame);
        return true;
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        Loop.Dispose();
        Window.Clear();
        Window.ReleaseLease();
        Reader.Pool.GiveBuffersToStore();
        file.Dispose();
    }
}
