// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Mov;

// The time of each sample of a track, from the stts atom, in media ticks of the track.
// One entry is a constant sample duration. Several entries are a variable frame rate.
internal sealed class TimeTable
{
    // The playhead of PingPong counts in two times the total ticks.
    public const long MaxTotalTicks = long.MaxValue / 2;

    private const int EntrySize = 8;

    private readonly TimeEntry[] entries;
    private readonly long[] firstSamples;
    private readonly long[] firstTicks;

    private TimeTable(TimeEntry[] entries, long[] firstSamples, long[] firstTicks, long sampleCount, long totalTicks)
    {
        this.entries = entries;
        this.firstSamples = firstSamples;
        this.firstTicks = firstTicks;
        SampleCount = sampleCount;
        TotalTicks = totalTicks;
    }

    public IReadOnlyList<TimeEntry> Entries => entries;

    public long SampleCount { get; }

    public long TotalTicks { get; }

    public static TimeTable Read(ReadOnlySpan<byte> body)
    {
        var reader = new AtomBodyReader(body, "stts");
        reader.ReadVersionAndFlags();
        var count = reader.ReadEntryCount(EntrySize);
        var entries = new TimeEntry[count];
        for (var index = 0; index < count; index++)
            entries[index] = new TimeEntry(reader.ReadUInt32(), reader.ReadUInt32());
        return FromEntries(entries);
    }

    // Throws MovFormatException when the total ticks are more than MaxTotalTicks.
    public static TimeTable FromEntries(IReadOnlyList<TimeEntry> entries)
    {
        var count = entries.Count;
        var firstSamples = new long[count];
        var firstTicks = new long[count];
        long sample = 0;
        long ticks = 0;
        for (var index = 0; index < count; index++)
        {
            firstSamples[index] = sample;
            firstTicks[index] = ticks;
            sample += entries[index].SampleCount;
            var total = ticks + (Int128)entries[index].SampleCount * entries[index].SampleDelta;
            if (total > MaxTotalTicks)
                throw new MovFormatException("The duration of a track is too long.");
            ticks = (long)total;
        }
        return new TimeTable(entries.ToArray(), firstSamples, firstTicks, sample, ticks);
    }

    // The start of a sample in media ticks. The sample after the last one gives TotalTicks.
    public long TicksOfSample(long sample)
    {
        if (sample == SampleCount)
            return TotalTicks;
        var entry = EntryOfSample(sample);
        return firstTicks[entry] + (sample - firstSamples[entry]) * entries[entry].SampleDelta;
    }

    public long DurationOfSample(long sample) => entries[EntryOfSample(sample)].SampleDelta;

    // The sample that plays at a media tick. A tick before 0 gives the first sample.
    // A tick at or past TotalTicks gives the last sample.
    public long SampleAtTicks(long ticks)
    {
        if (SampleCount == 0)
            throw new InvalidOperationException("The time table has no sample.");
        if (ticks <= 0)
            return 0;
        if (ticks >= TotalTicks)
            return SampleCount - 1;
        var entry = SortedSearch.LastIndexAtOrBefore(firstTicks, ticks);
        return firstSamples[entry] + (ticks - firstTicks[entry]) / entries[entry].SampleDelta;
    }

    private int EntryOfSample(long sample)
    {
        if (sample < 0 || sample >= SampleCount)
            throw new ArgumentOutOfRangeException(nameof(sample));
        return SortedSearch.LastIndexAtOrBefore(firstSamples, sample);
    }
}
