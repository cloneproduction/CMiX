// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// Reads the index of a MOV file from a seekable stream: the first video track and the first audio track.
// The top level atoms come in any order. The reader walks moov, trak, mdia, minf, stbl and edts,
// and gives the bodies of the table atoms to TrackAtoms. A track of another kind is skipped.
internal static class MovReader
{
    private const string VideoHandler = "vide";
    private const string AudioHandler = "soun";

    public static MovIndex Read(Stream stream)
    {
        var reader = new AtomReader(stream);
        MovTrack<VideoDescription>? video = null;
        MovTrack<AudioDescription>? audio = null;
        foreach (var trak in reader.ReadChildren(FindMoov(reader)))
        {
            if (trak.Type != "trak")
                continue;
            var atoms = new TrackAtoms();
            ReadContainer(reader, trak, atoms);
            var handler = atoms.HandlerType();
            if (handler == VideoHandler && video is null)
                video = atoms.ToVideoTrack(reader.Length);
            else if (handler == AudioHandler && audio is null)
                audio = atoms.ToAudioTrack(reader.Length);
        }
        if (video is null)
            throw new MovFormatException("The file has no video track.");
        if (!video.EditList.PlaysMediaFromStart)
            throw new MovFormatException("The edit list of the video track does not play the media from time 0 at rate 1.");
        return new MovIndex(video, audio);
    }

    private static AtomHeader FindMoov(AtomReader reader)
    {
        foreach (var atom in reader.ReadHeaders(0, reader.Length))
        {
            if (atom.Type == "moov")
                return atom;
        }
        throw new MovFormatException("The file has no moov atom.");
    }

    private static void ReadContainer(AtomReader reader, AtomHeader parent, TrackAtoms atoms)
    {
        foreach (var child in reader.ReadChildren(parent))
        {
            if (IsContainer(child.Type))
                ReadContainer(reader, child, atoms);
            else if (IsKept(child.Type, parent.Type))
                atoms.Keep(child.Type, reader.ReadBody(child));
        }
    }

    private static bool IsContainer(string type) => type is "mdia" or "minf" or "stbl" or "edts";

    // The hdlr atom of mdia names the kind of the track. The hdlr atom of minf names the data handler.
    private static bool IsKept(string type, string parentType)
    {
        if (type == "hdlr")
            return parentType == "mdia";
        return type is "mdhd" or "stsd" or "stts" or "stsc" or "stsz" or "stco" or "co64" or "elst";
    }
}
