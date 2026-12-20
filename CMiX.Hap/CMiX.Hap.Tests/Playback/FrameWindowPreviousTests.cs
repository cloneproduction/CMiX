// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Playback;

namespace CMiX.Hap.Tests.Playback;

// At a new generation the window keeps the last decoded frame, so a seek at each update shows the last decoded seek.
public class FrameWindowPreviousTests
{
    private static HapFrameLayout Layout => HapFrameLayout.For(HapType.Hap, 8, 8);

    [Fact]
    public void TryLeaseNewestBefore_WindowOfAnOlderGeneration_LeasesItsLastFrame()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 3, 7);

        Assert.True(window.TryLeaseNewestBefore(1, out var leased));

        Assert.Equal(7, leased.Frame);
    }

    [Fact]
    public void TryLeaseNewestBefore_AfterANewGeneration_LeasesThePreviousFrame()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 3, 7);

        window.Keep([20], 1);

        Assert.True(window.TryLeaseNewestBefore(2, out var leased));
        Assert.Equal(7, leased.Frame);
        Assert.Equal(1, pool.RentedCount);
    }

    [Fact]
    public void TryLeaseNewestBefore_GenerationOfTheLeasedFrame_GivesFalseAndKeepsTheLease()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 3, 7);
        window.TryLease(3, out _);

        Assert.False(window.TryLeaseNewestBefore(1, out _));

        Assert.True(window.TryLease(3, out var stillLeased));
        Assert.Equal(3, stillLeased.Frame);
    }

    [Fact]
    public void TryLeaseNewestBefore_NoOlderGeneration_GivesFalse()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 3);

        Assert.False(window.TryLeaseNewestBefore(0, out _));
    }

    [Fact]
    public void Keep_FrameOfTheNewGenerationHeld_ReturnsTheBufferOfThePreviousFrame()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 3, 7);
        window.Keep([20], 1);
        AddFrames(window, pool, 20);
        Assert.Equal(2, pool.RentedCount);

        window.Keep([20], 1);

        Assert.Equal(1, pool.RentedCount);
        Assert.False(window.TryLeaseNewestBefore(1, out _));
    }

    [Fact]
    public void Keep_LeasedPreviousFrame_KeepsItsBufferUntilTheRelease()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 7);
        window.Keep([20], 1);
        window.TryLeaseNewestBefore(1, out _);
        AddFrames(window, pool, 20);

        window.Keep([20], 1);
        Assert.Equal(2, pool.RentedCount);
        window.ReleaseLease();

        Assert.Equal(1, pool.RentedCount);
    }

    [Fact]
    public void Clear_WithAPreviousFrame_ReturnsEveryBuffer()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 3, 7);
        window.Keep([20], 1);

        window.Clear();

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
