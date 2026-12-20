// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;

namespace CMiX.Hap.Playback;

// The decoded frames that the reader holds, by frame index. A frame that leaves the window gives its buffer back to
// the pool. A new generation of the playhead anchor drops every frame.
internal sealed class FrameWindow
{
    private readonly FramePool pool;
    private readonly List<DecodedFrame> frames;
    private long generation;

    public FrameWindow(FramePool pool)
    {
        this.pool = pool;
        frames = new List<DecodedFrame>(pool.Capacity);
    }

    public int Count => frames.Count;

    public long Generation => generation;

    public bool TryGet(long frame, [MaybeNullWhen(false)] out DecodedFrame decoded)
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

    public bool Contains(long frame) => TryGet(frame, out _);

    // Keeps only the wanted frames of this generation.
    public void Keep(ReadOnlySpan<long> wanted, long generation)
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

    // Gives the buffer of the frame back to the pool when the frame is of another generation or is held already.
    public void Add(DecodedFrame frame)
    {
        if (frame.Generation != generation || Contains(frame.Frame))
        {
            pool.Return(frame.Buffer);
            return;
        }
        frames.Add(frame);
    }

    public void Clear()
    {
        for (var index = frames.Count - 1; index >= 0; index--)
            DropAt(index);
    }

    private void DropAt(int index)
    {
        pool.Return(frames[index].Buffer);
        frames.RemoveAt(index);
    }
}
