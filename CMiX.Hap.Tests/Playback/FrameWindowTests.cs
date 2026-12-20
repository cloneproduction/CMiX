// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Playback;

namespace CMiX.Hap.Tests.Playback;

public class FrameWindowTests
{
    private static readonly HapFrameLayout Layout = HapFrameLayout.For(HapType.Hap, 8, 8);

    [Fact]
    public void Keep_FramesNotWanted_DropsThemAndReturnsTheirBuffers()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 0, 1, 2, 3);

        window.Keep([2, 3, 4], 0);

        Assert.False(window.Contains(0));
        Assert.False(window.Contains(1));
        Assert.True(window.TryGet(2, out var held));
        Assert.Equal(2, held.Frame);
        Assert.Equal(2, pool.RentedCount);
    }

    [Fact]
    public void Keep_LastDecodedFrameNotWanted_StaysUntilTheNextFrameIsDecoded()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 0, 1, 2);

        window.Keep([5, 6], 0);

        Assert.False(window.Contains(0));
        Assert.False(window.Contains(1));
        Assert.True(window.Contains(2));
        Assert.Equal(1, pool.RentedCount);

        AddFrames(window, pool, 5);
        window.Keep([5, 6], 0);

        Assert.False(window.Contains(2));
        Assert.True(window.Contains(5));
        Assert.Equal(1, pool.RentedCount);
    }

    [Fact]
    public void Keep_NewGeneration_DropsEveryFrameAndKeepsTheBufferOfTheLast()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 0, 1, 2);

        window.Keep([0, 1, 2], 1);

        Assert.Equal(0, window.Count);
        Assert.Equal(1, window.Generation);
        Assert.Equal(1, pool.RentedCount);
    }

    [Fact]
    public void Add_FrameOfAnOldGeneration_ReturnsItsBuffer()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        window.Keep([], 2);

        window.Add(new DecodedFrame(0, 1, pool.Rent(), Layout));

        Assert.Equal(0, window.Count);
        Assert.Equal(0, pool.RentedCount);
    }

    [Fact]
    public void Add_FrameThatTheWindowHolds_ReturnsTheBufferOfTheCopy()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 0);

        window.Add(new DecodedFrame(0, 0, pool.Rent(), Layout));

        Assert.Equal(1, window.Count);
        Assert.Equal(1, pool.RentedCount);
    }

    [Fact]
    public void Clear_HeldFrames_ReturnsEveryBuffer()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 0, 1);

        window.Clear();

        Assert.Equal(0, window.Count);
        Assert.Equal(0, pool.RentedCount);
    }

    private static FramePool NewPool()
    {
        var capacity = ReadAheadRules.BufferCountOf(ReadAheadRules.WindowSize);
        return new FramePool(Layout.TotalByteCount, capacity, 16, new FrameBufferStore(capacity));
    }

    private static void AddFrames(FrameWindow window, FramePool pool, params long[] frames)
    {
        foreach (var frame in frames)
            window.Add(new DecodedFrame(frame, window.Generation, pool.Rent(), Layout));
    }
}
