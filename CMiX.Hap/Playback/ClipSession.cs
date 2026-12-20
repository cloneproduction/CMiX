// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// One open clip and the parts that it owns: the file, the reader with its window and pool, the reader thread,
// the playhead and the audio parts. Audio is null for a clip with no audio that plays. Dispose stops and joins the reader thread, gives the frame buffers back, then closes the file.
internal sealed class ClipSession : IDisposable
{
    private readonly ClipFile file;
    private bool disposed;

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

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        Loop.Dispose();
        Window.Clear();
        Window.ReleaseLease();
        file.Dispose();
    }
}
