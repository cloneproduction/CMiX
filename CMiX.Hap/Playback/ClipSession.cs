// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;

namespace CMiX.Hap.Playback;

// One open clip and the parts that it owns: the file, the reader with its window and pool, the reader thread,
// the playhead and the audio parts. Audio is null for a clip with no audio that plays.
// Dispose stops and joins the reader thread, gives the frame buffers back to the pool and to the store of the player,
// then closes the file.
internal sealed class ClipSession : IDisposable
{
    private readonly ClipFile file;
    private bool disposed;
    private bool failureTold;

    public ClipSession(ClipFile file, ClipReader reader, ReaderLoop loop, Playhead playhead, ClipInfo info, ClipAudio? audio)
    {
        this.file = file;
        Reader = reader;
        Loop = loop;
        Playhead = playhead;
        Info = info;
        Audio = audio;
    }

    public ClipReader Reader { get; }

    public ReaderLoop Loop { get; }

    public Playhead Playhead { get; }

    public ClipInfo Info { get; }

    public ClipAudio? Audio { get; }

    public FrameWindow Window => Reader.Window;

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
