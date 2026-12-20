// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

public class ReaderLoopTests
{
    private const int WindowSize = 4;

    [Fact]
    public void Request_PlayingForward_FillsTheWindowOnTheReaderThread()
    {
        var reader = FixtureClip.OpenReader("hap", WindowSize);
        using var loop = new ReaderLoop(reader);
        loop.Start();

        loop.Request(new ReaderRequest([3, 4, 5, 6], 1, PlayMode.Loop, 0, 0));

        Polling.Until(() => loop.Report.FramesDecoded == WindowSize, "the window fills");
        Assert.Equal([3, 4, 5, 6], FixtureClip.HeldFrames(reader, reader.FrameCount));
    }

    [Fact]
    public void Stop_RunningLoop_EndsTheThread()
    {
        using var loop = new ReaderLoop(FixtureClip.OpenReader("hap", WindowSize));
        loop.Start();
        Assert.True(loop.IsRunning);

        loop.Stop();

        Assert.False(loop.IsRunning);
    }

    [Fact]
    public void Stop_LoopThatDidNotStart_Returns()
    {
        using var loop = new ReaderLoop(FixtureClip.OpenReader("hap", WindowSize));

        loop.Stop();

        Assert.False(loop.IsRunning);
    }

    [Fact]
    public void Request_StreamThatThrows_RecordsTheErrorAndEndsTheThread()
    {
        var index = FixtureClip.ReadIndex("hap");
        var stream = new MemoryStream(File.ReadAllBytes(Fixtures.ClipPath("hap")));
        var reader = ClipReader.Create(new ClipFile(stream), index.Video.SampleTable, FixtureClip.LayoutOf(index), WindowSize, new FrameBufferStore(ReadAheadRules.BufferCountOf(WindowSize)));
        using var loop = new ReaderLoop(reader);
        stream.Dispose();
        loop.Start();

        loop.Request(new ReaderRequest([0, 1, 2, 3], 1, PlayMode.Loop, 0, 0));

        Polling.Until(() => !loop.IsRunning, "the reader thread ends");
        Assert.True(loop.Report.HasError);
        Assert.StartsWith("The reader of the clip stopped", loop.Report.ErrorMessage);
    }
}
