// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;

namespace CMiX.Hap.Playback;

// The decoded frames that the reader holds, by frame index. A frame that leaves the window gives its buffer back to
// the pool. A new generation of the playhead anchor drops every frame.
// The main thread leases the frame that it shows. A leased frame keeps its buffer until the next lease or the release.
// Every member runs under the lock of the pool. No member decodes.
internal sealed class FrameWindow
{
    private readonly FramePool pool;
    private readonly object gate;
    private readonly List<DecodedFrame> frames;
    private long generation;
    private DecodedFrame? leased;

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

    // The buffer of the leased frame goes back to the pool when the window does not hold the frame any more.
    public void ReleaseLease()
    {
        lock (gate)
        {
            if (leased != null && !frames.Contains(leased))
                pool.Return(leased.Buffer);
            leased = null;
        }
    }

    // Keeps only the wanted frames of this generation.
    public void Keep(ReadOnlySpan<long> wanted, long generation)
    {
        lock (gate)
        {
            if (generation != this.generation)
            {
                Clear();
                this.generation = generation;
                return;
            }
            for (var index = frames.Count - 1; index >= 0; index--)
            {
                if (!wanted.Contains(frames[index].Frame))
                    DropAt(index);
            }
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
            for (var index = frames.Count - 1; index >= 0; index--)
                DropAt(index);
        }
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

    // A leased frame leaves the window but keeps its buffer.
    private void DropAt(int index)
    {
        if (frames[index] != leased)
            pool.Return(frames[index].Buffer);
        frames.RemoveAt(index);
    }
}
