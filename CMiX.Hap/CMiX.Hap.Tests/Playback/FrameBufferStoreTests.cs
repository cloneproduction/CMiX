// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;

namespace CMiX.Hap.Tests.Playback;

public class FrameBufferStoreTests
{
    [Fact]
    public void TryTake_BufferOfTheSizeOfTheLastClip_GivesTheSameBuffer()
    {
        var store = new FrameBufferStore(2);
        var buffer = new byte[32];
        Assert.False(store.TryTake(32, out _));
        store.Give(buffer);

        Assert.True(store.TryTake(32, out var taken));

        Assert.Same(buffer, taken);
        Assert.Equal(0, store.Count);
    }

    [Fact]
    public void TryTake_OtherSize_DropsTheBuffers()
    {
        var store = new FrameBufferStore(2);
        store.TryTake(32, out _);
        store.Give(new byte[32]);

        Assert.False(store.TryTake(64, out _));

        Assert.Equal(0, store.Count);
    }

    // The closed clip gives its buffers after the next clip, of another size, asked for a buffer.
    [Fact]
    public void Give_BufferOfAnotherSizeThanTheLastTake_IsDropped()
    {
        var store = new FrameBufferStore(2);
        store.TryTake(64, out _);

        store.Give(new byte[32]);

        Assert.Equal(0, store.Count);
    }

    [Fact]
    public void Give_FullStore_DropsTheBuffer()
    {
        var store = new FrameBufferStore(2);
        store.TryTake(32, out _);

        for (var index = 0; index < 3; index++)
            store.Give(new byte[32]);

        Assert.Equal(2, store.Count);
    }
}
