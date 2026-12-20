// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using CMiX.Hap.Audio;

namespace CMiX.Hap.Tests.Audio;

public class SampleRingTests
{
    private const int Channels = 2;
    private const int BlockFrames = 4;

    [Fact]
    public void TryCopy_WrittenBlock_GivesItsFrames()
    {
        var ring = new SampleRing(Channels, BlockFrames, 3);
        ring.Write(5, [1, 2, 3, 4, 5, 6], 3, []);
        var copy = new float[ring.BlockSampleCount];

        Assert.True(ring.TryCopy(5, copy, out var count));

        Assert.Equal(3, count);
        Assert.Equal([1f, 2, 3, 4, 5, 6], copy[..6]);
    }

    [Fact]
    public void TryCopy_BlockThatTheRingDoesNotHold_GivesFalse()
    {
        var ring = new SampleRing(Channels, BlockFrames, 3);
        ring.Write(5, new float[8], 4, []);

        Assert.False(ring.TryCopy(6, new float[ring.BlockSampleCount], out _));
        Assert.False(ring.Holds(6));
        Assert.True(ring.Holds(5));
    }

    [Fact]
    public void Write_FullRing_ReplacesABlockThatIsNotKept()
    {
        var ring = new SampleRing(Channels, BlockFrames, 2);
        ring.Write(1, new float[8], 4, []);
        ring.Write(2, new float[8], 4, []);

        ring.Write(3, new float[8], 4, [2, 3]);

        Assert.False(ring.Holds(1));
        Assert.True(ring.Holds(2));
        Assert.True(ring.Holds(3));
    }

    [Fact]
    public void Write_EveryBlockKept_GivesFalse()
    {
        var ring = new SampleRing(Channels, BlockFrames, 2);
        ring.Write(1, new float[8], 4, []);
        ring.Write(2, new float[8], 4, []);

        Assert.False(ring.Write(3, new float[8], 4, [1, 2]));
    }

    // The producer writes blocks that hold their own index until the consumer has checked WantedCopies copies,
    // or until the time limit.
    [Fact]
    public void TryCopy_ProducerAndConsumerThreads_NeverGivesAMixedBlock()
    {
        const int WantedCopies = 2000;
        const int LimitMilliseconds = 5000;
        var ring = new SampleRing(Channels, 256, 4);
        var mixed = 0;
        var copies = 0;
        using var done = new ManualResetEventSlim();
        var producer = new Thread(() =>
        {
            var frames = new float[ring.BlockSampleCount];
            for (var write = 0; !done.IsSet; write++)
            {
                var block = write % 16;
                Array.Fill(frames, block);
                ring.Write(block, frames, 256, [block]);
            }
        });
        producer.Start();
        var copy = new float[ring.BlockSampleCount];
        var block = 0L;
        var limit = Stopwatch.StartNew();
        while (copies < WantedCopies && limit.ElapsedMilliseconds < LimitMilliseconds)
        {
            block = (block + 1) % 16;
            if (!ring.TryCopy(block, copy, out var count))
                continue;
            copies++;
            if (count != 256 || copy.Any(sample => sample != block))
                mixed++;
        }
        done.Set();
        producer.Join();

        Assert.Equal(0, mixed);
        Assert.Equal(WantedCopies, copies);
    }
}
