// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// The edits of a track, from the elst atom, versions 0 and 1. A track with no elst atom has no edit.
internal sealed class EditList
{
    private const double FixedOne = 65536.0;

    private readonly EditEntry[] entries;

    public EditList(EditEntry[] entries)
    {
        this.entries = entries;
    }

    public IReadOnlyList<EditEntry> Entries => entries;

    private const long EmptyEditMediaTime = -1;

    // The duration of an empty first edit in ticks of the movie: the time before the track starts. 0 with no empty edit.
    public long StartDelay
    {
        get
        {
            if (entries.Length > 0 && entries[0].MediaTime == EmptyEditMediaTime)
                return entries[0].SegmentDuration;
            return 0;
        }
    }

    // True when the list has no edit, or one edit from media time 0 at rate 1: the track plays its media as it is.
    // An empty first edit before that edit is allowed: StartDelay gives its duration.
    public bool PlaysMediaFromStart
    {
        get
        {
            var edits = entries.AsSpan();
            if (edits.Length > 0 && edits[0].MediaTime == EmptyEditMediaTime)
                edits = edits[1..];
            if (edits.Length == 0)
                return entries.Length == 0;
            if (edits.Length > 1)
                return false;
            return edits[0].MediaTime == 0 && edits[0].MediaRate == 1;
        }
    }

    public static EditList Read(ReadOnlySpan<byte> body)
    {
        var reader = new AtomBodyReader(body, "elst");
        var version = reader.ReadVersionAndFlags();
        if (version > 1)
            throw new MovFormatException($"The elst atom has the unknown version {version}.");
        var entrySize = 12;
        if (version == 1)
            entrySize = 20;
        var entries = new EditEntry[reader.ReadEntryCount(entrySize)];
        for (var index = 0; index < entries.Length; index++)
        {
            if (version == 1)
                entries[index] = new EditEntry(reader.ReadInt64(), reader.ReadInt64(), reader.ReadInt32() / FixedOne);
            else
                entries[index] = new EditEntry(reader.ReadUInt32(), reader.ReadInt32(), reader.ReadInt32() / FixedOne);
        }
        return new EditList(entries);
    }
}
