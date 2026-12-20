// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// Reads the index of a MOV file from a seekable stream: the first video track and the first audio track.
// The top level atoms come in any order. The reader walks moov, trak, mdia, minf, stbl and edts,
// and gives the bodies of the table atoms to TrackAtoms. The mvhd atom gives the movie timescale.
// A track of another kind is skipped. An audio track that cannot be read gives its error in the index, not an
// exception: the video still plays.
internal static class MovReader
{
    private const string VideoHandler = "vide";
    private const string AudioHandler = "soun";

    // trak, mdia, minf and stbl are 4 levels. The limit leaves room for a file that nests one more.
    private const int MaxContainerDepth = 8;

    public static MovIndex Read(Stream stream)
    {
        var reader = new AtomReader(stream);
        MovTrack<VideoDescription>? video = null;
        MovTrack<AudioDescription>? audio = null;
        var audioError = string.Empty;
        var movieTimescale = 0;
        foreach (var child in reader.ReadChildren(FindMoov(reader)))
        {
            if (child.Type == "mvhd")
                movieTimescale = ReadMovieTimescale(reader.ReadBody(child));
            if (child.Type != "trak")
                continue;
            var atoms = new TrackAtoms();
            ReadContainer(reader, child, atoms, 1);
            var handler = atoms.HandlerType();
            if (handler == VideoHandler && video is null)
                video = atoms.ToVideoTrack(reader.Length);
            else if (handler == AudioHandler && audio is null && audioError.Length == 0)
                audio = AudioTrackOrError(atoms, reader.Length, out audioError);
        }
        if (video is null)
            throw new MovFormatException("The file has no video track.");
        if (!video.EditList.PlaysMediaFromStart)
            throw new MovFormatException("The edit list of the video track does not play the media from time 0 at rate 1.");
        return new MovIndex(video, audio, audioError, movieTimescale);
    }

    private static MovTrack<AudioDescription>? AudioTrackOrError(TrackAtoms atoms, long fileLength, out string error)
    {
        error = string.Empty;
        try
        {
            return atoms.ToAudioTrack(fileLength);
        }
        catch (MovFormatException exception)
        {
            error = exception.Message;
            return null;
        }
    }

    // Version 1 has 64 bit creation and modification times before the timescale. Version 0 has 32 bit times.
    private static int ReadMovieTimescale(ReadOnlySpan<byte> body)
    {
        var reader = new AtomBodyReader(body, "mvhd");
        var timeSize = 4;
        if (reader.ReadVersionAndFlags() == 1)
            timeSize = 8;
        reader.Skip(2 * timeSize);
        return reader.ReadInt32();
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

    // A file with containers nested deeper than MaxContainerDepth is refused, so the walk cannot use up the stack.
    private static void ReadContainer(AtomReader reader, AtomHeader parent, TrackAtoms atoms, int depth)
    {
        if (depth > MaxContainerDepth)
            throw new MovFormatException($"The atoms of a track are nested deeper than {MaxContainerDepth} levels.");
        foreach (var child in reader.ReadChildren(parent))
        {
            if (IsContainer(child.Type))
                ReadContainer(reader, child, atoms, depth + 1);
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
