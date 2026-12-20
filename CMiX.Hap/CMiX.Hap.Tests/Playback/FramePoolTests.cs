// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;

namespace CMiX.Hap.Tests.Playback;

public class FramePoolTests
{
    [Fact]
    public void Rent_ReturnedBuffer_GivesTheSameBufferWithNoAllocation()
    {
        var pool = new FramePool(32, 2, 8, new FrameBufferStore(2));
        var first = pool.Rent();
        pool.Return(first);

        var second = pool.Rent();

        Assert.Same(first, second);
        Assert.Equal(1, pool.AllocationCount);
    }

    [Fact]
    public void Rent_NoFreeBufferAtCapacity_Throws()
    {
        var pool = new FramePool(32, 2, 8, new FrameBufferStore(2));
        pool.Rent();
        pool.Rent();

        Assert.Throws<InvalidOperationException>(() => pool.Rent());
    }

    [Fact]
    public void Return_BufferOfAnotherSize_Throws()
    {
        var pool = new FramePool(32, 2, 8, new FrameBufferStore(2));
        pool.Rent();

        Assert.Throws<ArgumentException>(() => pool.Return(new byte[16]));
    }

    [Fact]
    public void SampleBuffer_ReadTwice_AllocatesOnce()
    {
        var pool = new FramePool(32, 2, 8, new FrameBufferStore(2));

        Assert.Same(pool.SampleBuffer, pool.SampleBuffer);
        Assert.Equal(8, pool.SampleBuffer.Length);
        Assert.Equal(1, pool.AllocationCount);
    }
}
