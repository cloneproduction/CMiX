// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;

namespace CMiX.Hap.Playback;

// The frame buffers that a closed clip gives to the next clip of a player, so a clip of the same frame size makes
// no new buffer. The store holds buffers of one size only: the size that the last clip asked for.
// The pool of the closed clip gives its buffers on the task that closes the clip. The pool of the next clip takes
// them on its reader thread.
internal sealed class FrameBufferStore
{
    private readonly object gate = new();
    private readonly Stack<byte[]> buffers = new();
    private readonly int limit;
    private int wantedByteCount;

    public FrameBufferStore(int limit)
    {
        this.limit = limit;
    }

    public int Count
    {
        get
        {
            lock (gate)
                return buffers.Count;
        }
    }

    // A buffer of another size is of no use any more: the store drops its buffers.
    public bool TryTake(int byteCount, [NotNullWhen(true)] out byte[]? buffer)
    {
        lock (gate)
        {
            buffer = null;
            if (byteCount != wantedByteCount)
                buffers.Clear();
            wantedByteCount = byteCount;
            if (buffers.Count == 0)
                return false;
            buffer = buffers.Pop();
            return true;
        }
    }

    // Keeps the buffer when it has the size that the last clip asked for and the store is not full.
    public void Give(byte[] buffer)
    {
        lock (gate)
        {
            if (buffer.Length == wantedByteCount && buffers.Count < limit)
                buffers.Push(buffer);
        }
    }
}
