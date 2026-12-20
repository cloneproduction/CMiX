// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

// The reader thread of the clip is inside a read that does not end, as on a slow disk.
// Close and the open of the next clip do not wait for it. The file closes after the read ends.
public class ClipPlayerCloseTests
{
    private const int ReturnMilliseconds = 2000;

    [Fact]
    public void Close_ReaderInsideASlowRead_ReturnsAtOnceAndClosesTheFileAfterTheRead()
    {
        AssertReturnsDuringTheRead(player => player.Close(), ClipStatus.Closed);
    }

    [Fact]
    public void Open_ReaderOfTheLastClipInsideASlowRead_ReturnsAtOnceAndClosesTheFileAfterTheRead()
    {
        AssertReturnsDuringTheRead(player => player.Open(Fixtures.ClipPath("hap-noaudio")), ClipStatus.Opening);
    }

    private static void AssertReturnsDuringTheRead(Action<ClipPlayer> act, ClipStatus status)
    {
        var stream = new BlockingStream(File.ReadAllBytes(Fixtures.ClipPath("hap")));
        var session = SessionOf(stream);
        var pool = session.Reader.Pool;
        using var player = new ClipPlayer();
        player.Open(Task.FromResult(new ClipOpeningResult(new ClipState(ClipStatus.Ready, string.Empty, session.Info), session)));
        stream.Block();
        try
        {
            player.Update(new Transport(), 0, PlayerPolling.EngineFramesPerSecond);
            Polling.Until(() => stream.IsReading, "the reader thread waits in a read");

            var returned = Task.Run(() => act(player)).Wait(ReturnMilliseconds);

            Assert.True(returned, "The call waited for the read.");
            Assert.True(stream.IsReading);
            Assert.False(stream.IsClosed);
            Assert.Equal(status, player.State.Status);
            Assert.Null(player.Frame);
        }
        finally
        {
            stream.Release();
        }
        Polling.Until(() => stream.IsClosed, "the file closes");
        Assert.False(stream.ClosedDuringARead);
        Assert.False(session.Loop.IsRunning);
        Assert.Equal(0, pool.RentedCount);
    }

    private static ClipSession SessionOf(Stream stream)
    {
        var index = FixtureClip.ReadIndex("hap");
        var video = index.Video;
        var file = new ClipFile(stream);
        var store = new FrameBufferStore(ReadAheadRules.WindowSize + 1);
        var reader = ClipReader.Create(file, video.SampleTable, FixtureClip.LayoutOf(index), ReadAheadRules.WindowSize, store);
        var info = new ClipInfo(
            video.TimeTable.SampleCount, 30, 1.0 / 3, video.Description.Width, video.Description.Height,
            FixtureClip.LayoutOf(index).Type, false, 0, 0);
        return new ClipSession(
            file, reader, new ReaderLoop(reader), new Playhead(video.TimeTable, video.Timescale), info, null);
    }
}
