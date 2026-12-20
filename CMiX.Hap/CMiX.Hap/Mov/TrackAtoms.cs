// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// The atom bodies of one trak that the reader keeps, and the track that they make.
internal sealed class TrackAtoms
{
    public const string VideoHandler = "vide";
    public const string AudioHandler = "soun";

    private readonly Dictionary<string, byte[]> bodies = [];

    // Keeps the first body of each atom type.
    public void Keep(string type, byte[] body) => bodies.TryAdd(type, body);

    // The handler type of the hdlr atom: vide, soun, or another code. Empty when the track has no hdlr atom.
    public string HandlerType()
    {
        if (!bodies.TryGetValue("hdlr", out var body))
            return "";
        var reader = new AtomBodyReader(body, "hdlr");
        reader.ReadVersionAndFlags();
        reader.Skip(4);
        return reader.ReadFourCharacterCode();
    }

    public MovTrack<VideoDescription> ToVideoTrack(long fileLength)
    {
        var description = VideoDescription.Read(FirstSampleEntry());
        var sampleTable = ReadSampleTable(fileLength);
        var timeTable = ReadTimeTable(sampleTable);
        if (timeTable.SampleCount == 0)
            throw new MovFormatException("The video track has no frame.");
        return new MovTrack<VideoDescription>(
            TrackKind.Video, ReadTimescale(), description, sampleTable, timeTable, ReadEditList());
    }

    public MovTrack<AudioDescription> ToAudioTrack(long fileLength)
    {
        var description = AudioDescription.Read(FirstSampleEntry());
        var sampleTable = ReadSampleTable(fileLength);
        var timeTable = ReadTimeTable(sampleTable);
        return new MovTrack<AudioDescription>(
            TrackKind.Audio, ReadTimescale(), description, sampleTable, timeTable, ReadEditList());
    }

    private int ReadTimescale()
    {
        var reader = new AtomBodyReader(Body("mdhd"), "mdhd");
        var version = reader.ReadVersionAndFlags();
        if (version == 1)
            reader.Skip(16);
        else
            reader.Skip(8);
        var timescale = reader.ReadUInt32();
        if (timescale == 0 || timescale > int.MaxValue)
            throw new MovFormatException($"The {TrackName()} track has the timescale {timescale}.");
        return (int)timescale;
    }

    private SampleTable ReadSampleTable(long fileLength)
    {
        long[] chunkOffsets;
        if (bodies.TryGetValue("co64", out var co64))
            chunkOffsets = SampleTable.ReadChunkOffsets64(co64);
        else
            chunkOffsets = SampleTable.ReadChunkOffsets32(Body("stco"));
        return SampleTable.Read(Body("stsz"), Body("stsc"), chunkOffsets, fileLength);
    }

    private TimeTable ReadTimeTable(SampleTable sampleTable)
    {
        var timeTable = TimeTable.Read(Body("stts"));
        if (timeTable.SampleCount != sampleTable.SampleCount)
            throw new MovFormatException($"The stts and stsz atoms of the {TrackName()} track have a different sample count.");
        return timeTable;
    }

    private EditList ReadEditList()
    {
        if (bodies.TryGetValue("elst", out var body))
            return EditList.Read(body);
        return new EditList([]);
    }

    // The first entry of the stsd atom, from its size field to its end.
    private byte[] FirstSampleEntry()
    {
        var body = Body("stsd");
        var reader = new AtomBodyReader(body, "stsd");
        reader.ReadVersionAndFlags();
        var entryCount = reader.ReadUInt32();
        var atoms = new AtomReader(new MemoryStream(body, writable: false));
        var entries = atoms.ReadHeaders(reader.Position, body.Length).Take(1).ToList();
        if (entryCount == 0 || entries.Count == 0)
            throw new MovFormatException($"The stsd atom of the {TrackName()} track has no entry.");
        var entry = entries[0];
        return body.AsSpan((int)entry.Offset, (int)(entry.End - entry.Offset)).ToArray();
    }

    private byte[] Body(string type)
    {
        if (bodies.TryGetValue(type, out var body))
            return body;
        throw new MovFormatException($"The {TrackName()} track has no {type} atom.");
    }

    private string TrackName()
    {
        if (HandlerType() == VideoHandler)
            return "video";
        return "audio";
    }
}
