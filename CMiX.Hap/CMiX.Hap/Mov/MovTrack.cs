// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// One track of a MOV file: its kind, its timescale from mdhd, its sample description and its tables.
internal sealed class MovTrack<TDescription>
    where TDescription : class
{
    public MovTrack(
        TrackKind kind, int timescale, TDescription description, SampleTable sampleTable, TimeTable timeTable,
        EditList editList)
    {
        Kind = kind;
        Timescale = timescale;
        Description = description;
        SampleTable = sampleTable;
        TimeTable = timeTable;
        EditList = editList;
    }

    public TrackKind Kind { get; }

    // Media ticks per second.
    public int Timescale { get; }

    public TDescription Description { get; }

    public SampleTable SampleTable { get; }

    public TimeTable TimeTable { get; }

    public EditList EditList { get; }
}
