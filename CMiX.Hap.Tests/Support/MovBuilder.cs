// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Mov;
using static CMiX.Hap.Tests.Support.MovBytes;

namespace CMiX.Hap.Tests.Support;

// Builds a MOV file in memory: a video track, Hap1 by default, of 64 x 64 by default with one sample per chunk, and an optional
// audio track with one sample per audio frame of 4 bytes, sowt with 2 channels at 48000 Hz by default.
// mdat holds the video samples, then the audio chunks.
internal sealed class MovBuilder
{
    public const int AudioFrameSize = 4;

    public bool MoovFirst { get; init; }

    // mdat and moov get 64 bit sizes.
    public bool LargeAtomSizes { get; init; }

    public bool ChunkOffsets64 { get; init; }

    public bool HasVideo { get; init; } = true;

    public string VideoCodecTag { get; init; } = "Hap1";

    public int VideoWidth { get; init; } = 64;

    public int VideoHeight { get; init; } = 64;

    public int[] VideoSampleSizes { get; init; } = [100, 120, 90, 110];

    // The bytes of the video samples, one after the other. Null writes a pattern. The length is the sum of the sizes.
    public byte[]? VideoBytes { get; init; }

    public TimeEntry[] VideoTimes { get; init; } = [new TimeEntry(4, 512)];

    public int VideoTimescale { get; init; } = 15360;

    public EditEntry[]? VideoEdits { get; init; }

    // 0 makes a file with no audio track.
    public int AudioFrameCount { get; init; }

    // With AudioFrameCount 0, the file has an audio track with no sample.
    public bool HasEmptyAudioTrack { get; init; }

    public int AudioFramesPerChunk { get; init; } = 1024;

    public EditEntry[]? AudioEdits { get; init; }

    // The audio sample entry of the stsd atom.
    public byte[] AudioEntry { get; init; } = SampleEntry("sowt", SoundFields(0, 2, 16, 48000));

    // The sample size of the audio stsz atom. Older QuickTime files write 1.
    public int AudioSampleSize { get; init; } = AudioFrameSize;

    public int EditListVersion { get; init; }

    // The timescale of the mvhd atom: the unit of the edit durations.
    public int MovieTimescale { get; init; } = 600;

    // The atom of this type claims 1000 bytes more than it holds.
    public string? OversizedAtom { get; init; }

    public MemoryStream BuildStream() => new(Build(), writable: false);

    public byte[] Build()
    {
        var mdatBody = Concat(VideoData(), Zeros(AudioFrameCount * AudioFrameSize));
        var ftyp = Atom("ftyp", Code("qt  "), U32(0x200), Code("qt  "));
        var headerSize = 8;
        if (LargeAtomSizes)
            headerSize = 16;
        long mdatBodyStart = ftyp.Length + headerSize;
        if (MoovFirst)
            mdatBodyStart += Moov(0).Length;
        var moov = Moov(mdatBodyStart);
        var mdat = Container("mdat", mdatBody);
        if (MoovFirst)
            return Concat(ftyp, moov, mdat);
        return Concat(ftyp, mdat, moov);
    }

    // The file offset of a video sample, when mdat starts at mdatBodyStart.
    public long VideoOffset(long mdatBodyStart, int sample) => mdatBodyStart + VideoSampleSizes.Take(sample).Sum();

    private byte[] VideoData()
    {
        if (VideoBytes != null)
            return VideoBytes;
        var data = new byte[VideoSampleSizes.Sum()];
        for (var index = 0; index < data.Length; index++)
            data[index] = (byte)(index % 251);
        return data;
    }

    private byte[] Moov(long mdatBodyStart)
    {
        var children = new List<byte[]> { Body("mvhd", VersionAndFlags(0), U32(0), U32(0), U32(MovieTimescale), U32(0)) };
        if (HasVideo)
            children.Add(VideoTrak(mdatBodyStart));
        if (AudioFrameCount > 0 || HasEmptyAudioTrack)
            children.Add(AudioTrak(mdatBodyStart + VideoSampleSizes.Sum()));
        return Container("moov", Concat(children.ToArray()));
    }

    private byte[] VideoTrak(long mdatBodyStart)
    {
        var entry = SampleEntry(VideoCodecTag, Zeros(16), U16(VideoWidth), U16(VideoHeight), Zeros(50));
        var offsets = Enumerable.Range(0, VideoSampleSizes.Length).Select(sample => VideoOffset(mdatBodyStart, sample));
        var sizes = Concat(VideoSampleSizes.Select(size => U32(size)).ToArray());
        var stsz = Body("stsz", VersionAndFlags(0), U32(0), U32(VideoSampleSizes.Length), sizes);
        var stsc = Body("stsc", VersionAndFlags(0), U32(1), U32(1), U32(1), U32(1));
        var times = VideoTimes.Select(time => Concat(U32(time.SampleCount), U32(time.SampleDelta))).ToArray();
        var stts = Body("stts", VersionAndFlags(0), U32(VideoTimes.Length), Concat(times));
        return Trak("vide", VideoTimescale, entry, stts, stsc, stsz, offsets.ToArray(), VideoEdits);
    }

    private byte[] AudioTrak(long audioStart)
    {
        var chunkCount = (AudioFrameCount + AudioFramesPerChunk - 1) / AudioFramesPerChunk;
        var offsets = Enumerable.Range(0, chunkCount)
            .Select(chunk => audioStart + (long)chunk * AudioFramesPerChunk * AudioFrameSize);
        var last = AudioFrameCount - (chunkCount - 1) * AudioFramesPerChunk;
        var runs = Concat(U32(1), U32(AudioFramesPerChunk), U32(1));
        var runCount = 1;
        if (last != AudioFramesPerChunk)
        {
            runs = Concat(runs, U32(chunkCount), U32(last), U32(1));
            runCount = 2;
        }
        var stsc = Body("stsc", VersionAndFlags(0), U32(runCount), runs);
        var stsz = Body("stsz", VersionAndFlags(0), U32(AudioSampleSize), U32(AudioFrameCount));
        var stts = Body("stts", VersionAndFlags(0), U32(1), U32(AudioFrameCount), U32(1));
        return Trak("soun", 48000, AudioEntry, stts, stsc, stsz, offsets.ToArray(), AudioEdits);
    }

    private byte[] Trak(
        string handler, int timescale, byte[] entry, byte[] stts, byte[] stsc, byte[] stsz, long[] offsets,
        EditEntry[]? edits)
    {
        var mdhd = Body("mdhd", VersionAndFlags(0), U32(0), U32(0), U32(timescale), U32(0), U16(0), U16(0));
        var hdlr = Body("hdlr", VersionAndFlags(0), Code("mhlr"), Code(handler), Zeros(13));
        var dataHandler = Body("hdlr", VersionAndFlags(0), Code("dhlr"), Code("url "), Zeros(13));
        var stsd = Body("stsd", VersionAndFlags(0), U32(1), entry);
        var stbl = Body("stbl", stsd, stts, stsc, stsz, ChunkOffsets(offsets));
        var mdia = Body("mdia", mdhd, hdlr, Body("minf", dataHandler, stbl));
        if (edits is null)
            return Body("trak", mdia);
        return Body("trak", Body("edts", EditList(edits)), mdia);
    }

    private byte[] ChunkOffsets(long[] offsets)
    {
        if (ChunkOffsets64)
            return Body("co64", VersionAndFlags(0), U32(offsets.Length), Concat(offsets.Select(U64).ToArray()));
        return Body("stco", VersionAndFlags(0), U32(offsets.Length), Concat(offsets.Select(U32).ToArray()));
    }

    private byte[] EditList(EditEntry[] edits)
    {
        var entries = edits.Select(EditEntryBytes).ToArray();
        return Body("elst", VersionAndFlags(EditListVersion), U32(edits.Length), Concat(entries));
    }

    private byte[] EditEntryBytes(EditEntry edit)
    {
        var rate = U32((long)(edit.MediaRate * 65536));
        if (EditListVersion == 1)
            return Concat(U64(edit.SegmentDuration), U64(edit.MediaTime), rate);
        return Concat(U32(edit.SegmentDuration), U32(edit.MediaTime), rate);
    }

    private byte[] Container(string type, byte[] body)
    {
        if (LargeAtomSizes)
            return LargeAtom(type, body);
        return Body(type, body);
    }

    private byte[] Body(string type, params byte[][] parts)
    {
        var extraSize = 0;
        if (type == OversizedAtom)
            extraSize = 1000;
        return Atom(type, extraSize, parts);
    }
}
