// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Codec;
using CMiX.Hap.Mov;
using CMiX.Hap.Playback;

namespace CMiX.Hap.Tests.Support;

// Opens a fixture clip for the reader, and decodes its samples directly for a comparison.
internal static class FixtureClip
{
    public static MovIndex ReadIndex(string name)
    {
        using var file = File.OpenRead(Fixtures.ClipPath(name));
        return MovReader.Read(file);
    }

    public static HapFrameLayout LayoutOf(MovIndex index)
    {
        var video = index.Video.Description;
        Assert.True(HapCodecTag.TryParse(video.CodecTag, out var type), video.CodecTag);
        return HapFrameLayout.For(type, video.Width, video.Height);
    }

    public static ClipReader OpenReader(string name, int windowSize)
    {
        var index = ReadIndex(name);
        var file = ClipFile.OpenRead(Fixtures.ClipPath(name));
        return ClipReader.Create(file, index.Video.SampleTable, LayoutOf(index), windowSize, new FrameBufferStore(ReadAheadRules.BufferCountOf(windowSize)));
    }

    // The reader of the first length bytes of the clip.
    public static ClipReader OpenTruncatedReader(string name, long length, int windowSize)
    {
        var index = ReadIndex(name);
        var bytes = File.ReadAllBytes(Fixtures.ClipPath(name));
        var file = new ClipFile(new MemoryStream(bytes, 0, (int)length));
        return ClipReader.Create(file, index.Video.SampleTable, LayoutOf(index), windowSize, new FrameBufferStore(ReadAheadRules.BufferCountOf(windowSize)));
    }

    // The session of the fixture clip hap, with no audio, that reads the stream. Its reader thread does not run yet.
    public static ClipSession SessionOf(Stream stream)
    {
        var index = ReadIndex("hap");
        var video = index.Video;
        var file = new ClipFile(stream);
        var store = new FrameBufferStore(ReadAheadRules.BufferCountOf(ReadAheadRules.WindowSize));
        var reader = ClipReader.Create(file, video.SampleTable, LayoutOf(index), ReadAheadRules.WindowSize, store);
        var info = new ClipInfo(
            video.TimeTable.SampleCount, 30, 1.0 / 3, video.Description.Width, video.Description.Height,
            LayoutOf(index).Type, false, 0, 0);
        return new ClipSession(
            file, reader, new ReaderLoop(reader), new Playhead(video.TimeTable, video.Timescale),
            new Playhead(video.TimeTable, video.Timescale), ClipOpening.ClipKeyOf("hap.mov", video.TimeTable.TotalTicks),
            info, null);
    }

    public static byte[] DecodeDirectly(string name, long frame)
    {
        var index = ReadIndex(name);
        var layout = LayoutOf(index);
        var range = index.Video.SampleTable.RangeOf(frame);
        var sample = new byte[range.Length];
        using (var file = File.OpenRead(Fixtures.ClipPath(name)))
        {
            file.Position = range.Offset;
            file.ReadExactly(sample);
        }
        var output = new byte[layout.TotalByteCount];
        Assert.True(HapDecoder.TryDecode(sample, layout, output, out var error), error.ToString());
        return output;
    }

    // Steps the reader until the window holds every wanted frame.
    public static void Fill(ClipReader reader, long[] frames, long generation)
    {
        for (var index = 0; index < 64; index++)
        {
            if (!reader.Step(frames, generation))
                return;
        }
        Assert.Fail("The reader did not fill its window in 64 steps.");
    }

    public static long[] HeldFrames(ClipReader reader, long frameCount)
    {
        var held = new List<long>();
        for (long frame = 0; frame < frameCount; frame++)
        {
            if (reader.Window.Contains(frame))
                held.Add(frame);
        }
        return held.ToArray();
    }
}
