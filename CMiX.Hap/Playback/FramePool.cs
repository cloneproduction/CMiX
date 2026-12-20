// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// The buffers of one clip: the decoded frames, all of one size, and one buffer for the bytes of a sample.
// A buffer is made at its first use only, or taken from the store of the player, which holds the buffers of the
// closed clip. After that the pool gives the same buffers again.
// The reader thread and the main thread share the pool and its frame window under the one lock Gate.
internal sealed class FramePool
{
    private readonly object gate = new();
    private readonly int frameByteCount;
    private readonly int capacity;
    private readonly int sampleByteCount;
    private readonly Stack<byte[]> free;
    private readonly FrameBufferStore store;
    private int frameCount;
    private byte[]? sampleBuffer;

    public FramePool(int frameByteCount, int capacity, int sampleByteCount, FrameBufferStore store)
    {
        this.store = store;
        this.frameByteCount = frameByteCount;
        this.capacity = capacity;
        this.sampleByteCount = sampleByteCount;
        free = new Stack<byte[]>(capacity);
    }

    public object Gate => gate;

    public int Capacity => capacity;

    // The count of the buffers that the pool made, the sample buffer included.
    public int AllocationCount { get; private set; }

    public int RentedCount
    {
        get
        {
            lock (gate)
                return frameCount - free.Count;
        }
    }

    // The buffer for the bytes of one sample. It holds the largest sample of the track.
    public byte[] SampleBuffer
    {
        get
        {
            if (sampleBuffer == null)
            {
                sampleBuffer = new byte[sampleByteCount];
                AllocationCount++;
            }
            return sampleBuffer;
        }
    }

    public byte[] Rent()
    {
        lock (gate)
        {
            if (free.Count > 0)
                return free.Pop();
            if (frameCount == capacity)
                throw new InvalidOperationException("The frame pool has no free buffer.");
            frameCount++;
            if (store.TryTake(frameByteCount, out var kept))
                return kept;
            AllocationCount++;
        }
        return new byte[frameByteCount];
    }

    // Gives the free buffers to the store, for the next clip. The clip is closed: it rents no buffer after this.
    public void GiveBuffersToStore()
    {
        lock (gate)
        {
            while (free.Count > 0)
            {
                store.Give(free.Pop());
                frameCount--;
            }
        }
    }

    public void Return(byte[] buffer)
    {
        if (buffer.Length != frameByteCount)
            throw new ArgumentException("The buffer does not come from this pool.", nameof(buffer));
        lock (gate)
        {
            if (free.Count == frameCount)
                throw new InvalidOperationException("The frame pool has all its buffers.");
            free.Push(buffer);
        }
    }
}
