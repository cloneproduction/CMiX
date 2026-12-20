// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;
using CMiX.Hap.Mov;
using CMiX.Hap.Playback;
using CMiX.Hap.Tests.Support;

namespace CMiX.Hap.Tests.Playback;

// The hap fixture has 16000 audio frames at 48 kHz in chunks of 1024 frames: blocks 0 to 15.
public class ClipAudioReaderTests
{
    private const string Name = "hap";

    [Fact]
    public void Step_Forward_FillsTheRingWithTheDecodedFrames()
    {
        var reader = Open(ClipFile.OpenRead(Fixtures.ClipPath(Name)));
        var pcm = PcmFixture.Read(Name, (int)reader.FrameCount);

        Fill(reader, 3000, 1, PlayMode.PlayOnceAndHold, 0);

        var copy = new float[reader.Ring.BlockSampleCount];
        for (long block = 0; block < 16; block++)
        {
            Assert.True(reader.Ring.TryCopy(block, 0, copy, out var count), $"Block {block}");
            var first = (int)block * reader.Ring.BlockFrames * 2;
            Assert.Equal(pcm.Samples.AsSpan(first, count * 2).ToArray(), copy[..(count * 2)]);
        }
        Assert.Equal(0, reader.FailureCount);
    }

    [Fact]
    public void Step_LoopNearTheEnd_ReadsTheStartOfTheClipToo()
    {
        var reader = Open(ClipFile.OpenRead(Fixtures.ClipPath(Name)));

        Fill(reader, 15900, 1, PlayMode.Loop, 0);

        Assert.True(reader.Ring.Holds(15, 0));
        Assert.True(reader.Ring.Holds(0, 0));
    }

    [Fact]
    public void Step_NewGeneration_ReadsTheBlocksAgain()
    {
        var reader = Open(ClipFile.OpenRead(Fixtures.ClipPath(Name)));
        Fill(reader, 0, 1, PlayMode.Loop, 0);

        Assert.True(reader.Step(0, 1, PlayMode.Loop, 1));

        Assert.True(reader.Ring.Holds(0, 1));
    }

    [Fact]
    public void Step_FileCutInsideTheAudio_RecordsAnAudioFailure()
    {
        var index = FixtureClip.ReadIndex(Name);
        var cut = index.Audio!.SampleTable.ChunkOf(5000).Offset + 10;
        var bytes = File.ReadAllBytes(Fixtures.ClipPath(Name));
        var reader = Open(new ClipFile(new MemoryStream(bytes, 0, (int)cut)));

        Fill(reader, 0, 1, PlayMode.PlayOnceAndHold, 0);

        Assert.True(reader.Ring.Holds(3, 0));
        Assert.False(reader.Ring.Holds(4, 0));
        Assert.True(reader.FailureCount > 0);
        Assert.Equal(new AudioFailure(15 * 1024, 16000 - 15 * 1024), reader.LastFailure);
        Assert.False(reader.Step(0, 1, PlayMode.PlayOnceAndHold, 0));
    }

    private static ClipAudioReader Open(ClipFile file)
    {
        var track = FixtureClip.ReadIndex(Name).Audio!;
        Assert.True(PcmFormat.TryFrom(track.Description, out var format));
        var ring = SampleRing.ForOneSecond(format.ChannelCount, format.SampleRate);
        return new ClipAudioReader(file, track.SampleTable, format, ring);
    }

    private static void Fill(ClipAudioReader reader, long frame, int direction, PlayMode mode, long generation)
    {
        while (reader.Step(frame, direction, mode, generation))
        {
        }
    }
}
