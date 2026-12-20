// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

// The player gives one frame buffer store to every clip that it opens.
public class ClipOpeningTests
{
    private static readonly long[] Frames = [0, 1, 2, 3];

    [Fact]
    public void Open_ClipOfTheSameFrameSizeAfterAClosedClip_MakesNoFrameBuffer()
    {
        var store = new FrameBufferStore(ReadAheadRules.BufferCountOf(ReadAheadRules.WindowSize));
        var first = OpenAndDecode("hap", store);
        first.Dispose();
        Assert.Equal(Frames.Length, store.Count);

        using var second = OpenAndDecode("hap-noaudio", store);

        Assert.Equal(Frames.Length, second.Reader.Pool.RentedCount);
        Assert.Equal(1, second.Reader.Pool.AllocationCount);
        Assert.Equal(0, store.Count);
    }

    [Fact]
    public void Open_ClipOfAnotherFrameSizeAfterAClosedClip_DropsTheBuffersOfTheStore()
    {
        var store = new FrameBufferStore(ReadAheadRules.BufferCountOf(ReadAheadRules.WindowSize));
        var first = OpenAndDecode("hap", store);
        first.Dispose();

        using var second = OpenAndDecode("hapq", store);

        Assert.Equal(1 + Frames.Length, second.Reader.Pool.AllocationCount);
        Assert.Equal(0, store.Count);
    }

    private static ClipSession OpenAndDecode(string name, FrameBufferStore store)
    {
        var session = ClipOpening.Open(Fixtures.ClipPath(name), store, TimeProvider.System).Session!;
        FixtureClip.Fill(session.Reader, Frames, 0);
        return session;
    }
}
