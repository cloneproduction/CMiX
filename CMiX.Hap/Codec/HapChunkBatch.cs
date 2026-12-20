// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.ExceptionServices;

namespace CMiX.Hap.Codec;

// Decodes the chunks of one chunked plane on pool threads and on the calling thread, and waits for all chunks.
// Each thread takes the next chunk index until no chunk is left, so each chunk decodes once.
// The first bad chunk in chunk order gives the result. A chunk after it does not decode.
// A pool thread that starts late finds no chunk and writes nothing.
internal sealed class HapChunkBatch : IThreadPoolWorkItem
{
    private const int NoFailure = int.MaxValue;

    private readonly HapChunkTable table;
    private readonly ReadOnlyMemory<byte> sample;
    private readonly Memory<byte> plane;
    private readonly int chunkCount;
    private int nextChunk;
    private int doneChunks;
    private int firstFailure = NoFailure;
    private Exception? failureException;

    public HapChunkBatch(HapChunkTable table, ReadOnlyMemory<byte> sample, Memory<byte> plane)
    {
        this.table = table;
        this.sample = sample;
        this.plane = plane;
        chunkCount = table.Chunks.Count;
    }

    // Returns false when a chunk is bad. Throws the exception of the first bad chunk when its decode threw.
    public bool TryDecode()
    {
        var helpers = Math.Min(chunkCount, Environment.ProcessorCount) - 1;
        for (var index = 0; index < helpers; index++)
            ThreadPool.UnsafeQueueUserWorkItem(this, preferLocal: false);
        DecodeChunks();
        WaitForAllChunks();
        if (firstFailure == NoFailure)
            return true;
        if (failureException != null)
            ExceptionDispatchInfo.Capture(failureException).Throw();
        return false;
    }

    void IThreadPoolWorkItem.Execute() => DecodeChunks();

    private void DecodeChunks()
    {
        while (true)
        {
            var index = Interlocked.Increment(ref nextChunk) - 1;
            if (index >= chunkCount)
                return;
            DecodeChunk(index);
            if (Interlocked.Increment(ref doneChunks) == chunkCount)
                SignalAllChunksDone();
        }
    }

    private void DecodeChunk(int index)
    {
        if (index > Volatile.Read(ref firstFailure))
            return;
        try
        {
            if (!table.Chunks[index].TryDecode(sample.Span, plane.Span))
                KeepFailure(index, null);
        }
        catch (Exception exception)
        {
            KeepFailure(index, exception);
        }
    }

    private void KeepFailure(int index, Exception? exception)
    {
        lock (this)
        {
            if (index > firstFailure)
                return;
            failureException = exception;
            Volatile.Write(ref firstFailure, index);
        }
    }

    private void SignalAllChunksDone()
    {
        lock (this)
            Monitor.PulseAll(this);
    }

    private void WaitForAllChunks()
    {
        lock (this)
        {
            while (Volatile.Read(ref doneChunks) < chunkCount)
                Monitor.Wait(this);
        }
    }
}
