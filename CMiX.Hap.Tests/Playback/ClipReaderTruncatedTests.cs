// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

// The file ends 10 bytes into the sample of frame 5, so the frames from 5 have no full sample.
public class ClipReaderTruncatedTests
{
    private const int Forward = 1;
    private const int WindowSize = ReadAheadRules.DefaultWindowSize;
    private const string Name = "hap";

    [Fact]
    public void Step_SamplesPastTheEnd_RecordsAFailureForEachMissingFrame()
    {
        var reader = OpenCutAtFrame5();

        FixtureClip.Fill(reader, 4, Forward, 1, PlayMode.Loop, 0);

        Assert.Equal([4], FixtureClip.HeldFrames(reader, reader.FrameCount));
        Assert.Equal(3, reader.FailureCount);
        Assert.Equal(new FrameFailure(7, HapDecodeError.Truncated), reader.LastFailure);
        Assert.Equal(1, reader.Pool.RentedCount);
    }

    [Fact]
    public void Step_FailedFramesStillWanted_DoesNotReadThemAgain()
    {
        var reader = OpenCutAtFrame5();
        FixtureClip.Fill(reader, 4, Forward, 1, PlayMode.Loop, 0);

        Assert.False(reader.Step(4, Forward, 1, PlayMode.Loop, 0));

        Assert.Equal(3, reader.FailureCount);
    }

    [Fact]
    public void Step_NewGeneration_ReadsTheFailedFramesAgain()
    {
        var reader = OpenCutAtFrame5();
        FixtureClip.Fill(reader, 4, Forward, 1, PlayMode.Loop, 0);

        FixtureClip.Fill(reader, 4, Forward, 1, PlayMode.Loop, 1);

        Assert.Equal(6, reader.FailureCount);
    }

    [Fact]
    public void Step_FramesBeforeTheCut_DecodeAsTheDirectDecode()
    {
        var reader = OpenCutAtFrame5();

        FixtureClip.Fill(reader, 1, Forward, 1, PlayMode.Loop, 0);

        Assert.Equal([1, 2, 3, 4], FixtureClip.HeldFrames(reader, reader.FrameCount));
        Assert.True(reader.Window.TryGet(4, out var decoded));
        Assert.Equal(FixtureClip.DecodeDirectly(Name, 4), decoded.Bytes.ToArray());
        Assert.Null(reader.LastFailure);
    }

    private static ClipReader OpenCutAtFrame5()
    {
        var index = FixtureClip.ReadIndex(Name);
        var cut = index.Video.SampleTable.RangeOf(5).Offset + 10;
        Assert.True(index.Video.SampleTable.RangeOf(4).End <= cut);
        return FixtureClip.OpenTruncatedReader(Name, cut, WindowSize);
    }
}
