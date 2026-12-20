// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// The fields of the first entry of the stsd atom of an audio track, sound description versions 0, 1 and 2.
// The reader keeps the fields as the file gives them. PcmFormat decides the sample format from them.
// A field of another version is 0.
internal sealed record AudioDescription
{
    private const int VersionOffset = 16;
    private const int Version0Size = 36;
    private const int Version1Size = 52;
    private const int Version2Size = 72;

    public required string CodecTag { get; init; }

    public int Version { get; init; }

    // Version 0 and 1: the channel count. Version 2 writes 3 here.
    public int ChannelCount { get; init; }

    // The sample size field in bits. ffmpeg writes 16 for in24, in32, fl32 and fl64.
    public int SampleSize { get; init; }

    public int CompressionId { get; init; }

    public int PacketSize { get; init; }

    // Version 0 and 1: the integer part of the 16.16 sample rate.
    public int SampleRate { get; init; }

    public int SamplesPerPacket { get; init; }

    public int BytesPerPacket { get; init; }

    public int BytesPerFrame { get; init; }

    public int BytesPerSample { get; init; }

    public double Version2SampleRate { get; init; }

    public int Version2ChannelCount { get; init; }

    public int BitsPerChannel { get; init; }

    public uint FormatFlags { get; init; }

    public int BytesPerAudioPacket { get; init; }

    public int FramesPerAudioPacket { get; init; }

    // The value of the enda atom, in the wave atom or in the entry, or null when there is none.
    // ffmpeg writes 1 for little endian samples.
    public int? EndianFlag { get; init; }

    // Reads an audio sample entry, with its size and its codec tag at the start.
    public static AudioDescription Read(byte[] entry)
    {
        var reader = new AtomBodyReader(entry, "stsd");
        reader.Skip(4);
        var codecTag = reader.ReadFourCharacterCode();
        reader.MoveTo(VersionOffset);
        var version = reader.ReadUInt16();
        reader.Skip(6);
        var description = new AudioDescription
        {
            CodecTag = codecTag,
            Version = version,
            ChannelCount = reader.ReadUInt16(),
            SampleSize = reader.ReadUInt16(),
            CompressionId = reader.ReadInt16(),
            PacketSize = reader.ReadUInt16(),
            SampleRate = (int)(reader.ReadUInt32() >> 16),
        };
        var extensionsStart = Version0Size;
        if (version == 1)
        {
            description = ReadVersion1(ref reader, description);
            extensionsStart = Version1Size;
        }
        else if (version == 2)
        {
            description = ReadVersion2(ref reader, description);
            extensionsStart = Version2Size;
        }
        else if (version != 0)
        {
            throw new MovFormatException($"The audio track has the unknown sound description version {version}.");
        }
        return description with { EndianFlag = ReadEndianFlag(entry, extensionsStart) };
    }

    private static AudioDescription ReadVersion1(ref AtomBodyReader reader, AudioDescription description) =>
        description with
        {
            SamplesPerPacket = Count(reader.ReadUInt32()),
            BytesPerPacket = Count(reader.ReadUInt32()),
            BytesPerFrame = Count(reader.ReadUInt32()),
            BytesPerSample = Count(reader.ReadUInt32()),
        };

    private static AudioDescription ReadVersion2(ref AtomBodyReader reader, AudioDescription description)
    {
        reader.Skip(4);
        var sampleRate = reader.ReadDouble();
        var channelCount = Count(reader.ReadUInt32());
        reader.Skip(4);
        return description with
        {
            Version2SampleRate = sampleRate,
            Version2ChannelCount = channelCount,
            BitsPerChannel = Count(reader.ReadUInt32()),
            FormatFlags = reader.ReadUInt32(),
            BytesPerAudioPacket = Count(reader.ReadUInt32()),
            FramesPerAudioPacket = Count(reader.ReadUInt32()),
        };
    }

    // Finds enda in the atoms after the fixed fields, or in a wave atom among them.
    private static int? ReadEndianFlag(byte[] entry, int extensionsStart)
    {
        var atoms = new AtomReader(new MemoryStream(entry, writable: false));
        foreach (var atom in atoms.ReadHeaders(extensionsStart, entry.Length))
        {
            if (atom.Type == "enda")
                return EndianFlagOf(atoms.ReadBody(atom));
            if (atom.Type != "wave")
                continue;
            foreach (var child in atoms.ReadChildren(atom))
            {
                if (child.Type == "enda")
                    return EndianFlagOf(atoms.ReadBody(child));
            }
        }
        return null;
    }

    private static int EndianFlagOf(byte[] body)
    {
        var reader = new AtomBodyReader(body, "enda");
        return reader.ReadUInt16();
    }

    private static int Count(uint value)
    {
        if (value > int.MaxValue)
            throw new MovFormatException("A field of the audio sample description is too large.");
        return (int)value;
    }
}
