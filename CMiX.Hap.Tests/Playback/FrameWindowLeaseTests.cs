// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Playback;

namespace CMiX.Hap.Tests.Playback;

// The main thread leases the frame that it shows. The pool gets the buffer back only at the next lease or the release.
public class FrameWindowLeaseTests
{
    private static HapFrameLayout Layout => HapFrameLayout.For(HapType.Hap, 8, 8);

    [Fact]
    public void Keep_LeasedFrameOfAnOldGeneration_KeepsItsBuffer()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 0, 1);
        Assert.True(window.TryLease(0, out var leased));

        window.Keep([5], 1);

        Assert.Equal(0, window.Count);
        Assert.Equal(2, pool.RentedCount);
        Assert.Equal(0, leased.Frame);
    }

    [Fact]
    public void TryLease_NextFrame_ReturnsTheBufferOfTheDroppedLease()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 0, 1);
        window.TryLease(0, out _);
        window.Keep([1], 0);
        Assert.Equal(2, pool.RentedCount);

        Assert.True(window.TryLease(1, out var next));

        Assert.Equal(1, next.Frame);
        Assert.Equal(1, pool.RentedCount);
    }

    [Fact]
    public void TryLease_FrameNotHeld_GivesFalseAndKeepsTheLastLease()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 0);
        window.TryLease(0, out _);
        window.Keep([], 1);

        Assert.False(window.TryLease(3, out _));

        Assert.Equal(1, pool.RentedCount);
    }

    [Fact]
    public void TryLeaseFirst_FirstCandidateNotHeld_LeasesTheNextHeldCandidate()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 2, 4);

        Assert.True(window.TryLeaseFirst([5, 4, 3, 2], 0, out var leased));

        Assert.Equal(4, leased.Frame);
    }

    [Fact]
    public void TryLeaseFirst_FrameOfAnotherGeneration_GivesFalseAndKeepsTheLastLease()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 0, 1);
        window.TryLease(0, out _);

        Assert.False(window.TryLeaseFirst([1], 1, out _));

        Assert.True(window.TryLease(0, out var stillLeased));
        Assert.Equal(0, stillLeased.Frame);
        Assert.Equal(2, pool.RentedCount);
    }

    [Fact]
    public void TryLeaseFirst_NextFrame_ReturnsTheBufferOfTheDroppedLease()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 0, 1);
        window.TryLease(0, out _);
        window.Keep([1], 0);

        Assert.True(window.TryLeaseFirst([2, 1], 0, out var next));

        Assert.Equal(1, next.Frame);
        Assert.Equal(1, pool.RentedCount);
    }

    [Fact]
    public void ReleaseLease_FrameStillHeld_KeepsItInTheWindow()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 0);
        window.TryLease(0, out _);

        window.ReleaseLease();

        Assert.True(window.Contains(0));
        Assert.Equal(1, pool.RentedCount);
    }

    [Fact]
    public void Clear_ThenReleaseLease_ReturnsEveryBuffer()
    {
        var pool = NewPool();
        var window = new FrameWindow(pool);
        AddFrames(window, pool, 0, 1, 2);
        window.TryLease(1, out _);

        window.Clear();
        Assert.Equal(1, pool.RentedCount);
        window.ReleaseLease();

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
