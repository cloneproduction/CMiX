// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;

namespace CMiX.Hap.Playback;

// The decoded frames that the reader holds, by frame index. A frame that leaves the window gives its buffer back to
// the pool. The last decoded frame stays until the next frame is decoded, so a reader that is slower than the clip
// still gives a frame to show. A new generation of the playhead anchor drops every frame but the last decoded one, which stays as the
// previous frame until a frame of the new generation is decoded.
// The main thread leases the frame that it shows. A leased frame keeps its buffer until the next lease or the release.
// Every member runs under the lock of the pool. No member decodes.
internal sealed class FrameWindow
{
    private readonly FramePool pool;
    private readonly object gate;
    private readonly List<DecodedFrame> frames;
    private long generation;
    private DecodedFrame? leased;
    private DecodedFrame? previous;

    public FrameWindow(FramePool pool)
    {
        this.pool = pool;
        gate = pool.Gate;
        frames = new List<DecodedFrame>(pool.Capacity);
    }

    public int Count
    {
        get
        {
            lock (gate)
                return frames.Count;
        }
    }

    public long Generation
    {
        get
        {
            lock (gate)
                return generation;
        }
    }

    public bool TryGet(long frame, [MaybeNullWhen(false)] out DecodedFrame decoded)
    {
        lock (gate)
            return TryFind(frame, out decoded);
    }

    public bool Contains(long frame) => TryGet(frame, out _);

    // Leases the frame for the main thread and releases the frame of the last lease.
    // Gives false and keeps the last lease when the window does not hold the frame.
    public bool TryLease(long frame, [MaybeNullWhen(false)] out DecodedFrame decoded)
    {
        lock (gate)
        {
            if (!TryFind(frame, out decoded))
                return false;
            Lease(decoded);
            return true;
        }
    }

    // Leases the first of the frames that the window holds for the generation, as TryLease does.
    // Gives false and keeps the last lease when the window holds none of them.
    public bool TryLeaseFirst(ReadOnlySpan<long> candidates, long generation, [MaybeNullWhen(false)] out DecodedFrame decoded)
    {
        lock (gate)
        {
            foreach (var frame in candidates)
            {
                if (TryFind(frame, out decoded) && decoded.Generation == generation)
                {
                    Lease(decoded);
                    return true;
                }
            }
            decoded = null;
            return false;
        }
    }

    // Leases the last decoded frame of a generation before the given one, as TryLease does, when its generation is
    // newer than the generation of the leased frame. So a seek at each update shows the last seek that is decoded.
    // Gives false and keeps the last lease else.
    public bool TryLeaseNewestBefore(long generation, [MaybeNullWhen(false)] out DecodedFrame decoded)
    {
        lock (gate)
        {
            decoded = NewestBefore(generation);
            if (decoded == null || (leased != null && decoded.Generation <= leased.Generation))
            {
                decoded = null;
                return false;
            }
            Lease(decoded);
            return true;
        }
    }

    // The buffer of the leased frame goes back to the pool when the window does not hold the frame any more.
    public void ReleaseLease()
    {
        lock (gate)
        {
            if (leased != null && !frames.Contains(leased) && leased != previous)
                pool.Return(leased.Buffer);
            leased = null;
        }
    }

    // Keeps only the wanted frames of this generation and the last decoded frame. At a new generation, the last decoded frame becomes the
    // previous frame. The previous frame goes when the window holds a frame of its generation.
    public void Keep(ReadOnlySpan<long> wanted, long generation)
    {
        lock (gate)
        {
            if (generation != this.generation)
            {
                KeepLastAsPrevious();
                DropFrames();
                this.generation = generation;
                return;
            }
            for (var index = frames.Count - 2; index >= 0; index--)
            {
                if (!wanted.Contains(frames[index].Frame))
                    DropAt(index);
            }
            if (frames.Count > 0)
                DropPrevious();
        }
    }

    // Gives the buffer of the frame back to the pool when the frame is of another generation or is held already.
    public void Add(DecodedFrame frame)
    {
        lock (gate)
        {
            if (frame.Generation != generation || TryFind(frame.Frame, out _))
            {
                pool.Return(frame.Buffer);
                return;
            }
            frames.Add(frame);
        }
    }

    public void Clear()
    {
        lock (gate)
        {
            DropFrames();
            DropPrevious();
        }
    }

    // The last decoded frame of the window when the window is of an older generation, else the previous frame.
    private DecodedFrame? NewestBefore(long generation)
    {
        if (this.generation < generation && frames.Count > 0)
            return frames[^1];
        if (previous != null && previous.Generation < generation)
            return previous;
        return null;
    }

    private void KeepLastAsPrevious()
    {
        if (frames.Count == 0)
            return;
        DropPrevious();
        previous = frames[^1];
    }

    // A leased previous frame keeps its buffer.
    private void DropPrevious()
    {
        if (previous != null && previous != leased)
            pool.Return(previous.Buffer);
        previous = null;
    }

    private void DropFrames()
    {
        for (var index = frames.Count - 1; index >= 0; index--)
            DropAt(index);
    }

    private bool TryFind(long frame, [MaybeNullWhen(false)] out DecodedFrame decoded)
    {
        foreach (var held in frames)
        {
            if (held.Frame == frame)
            {
                decoded = held;
                return true;
            }
        }
        decoded = null;
        return false;
    }

    private void Lease(DecodedFrame decoded)
    {
        if (decoded == leased)
            return;
        ReleaseLease();
        leased = decoded;
    }

    // A leased frame and the previous frame leave the window but keep their buffers.
    private void DropAt(int index)
    {
        if (frames[index] != leased && frames[index] != previous)
            pool.Return(frames[index].Buffer);
        frames.RemoveAt(index);
    }
}
