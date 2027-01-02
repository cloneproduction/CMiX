// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Networking.Sync.Store;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// Says how long an engine is behind the stream, and when that is late. It remembers when each tail of the stream was first seen.
// It holds nothing of an engine: the line of the engine keeps the time it was first seen and its age at the last reading.
// Each time is the time since one fixed start of the caller.
public sealed class EngineLateness
{
    // One hour of edits without a pause, with one reading every 2 s.
    public const int MaxTails = 1800;

    private readonly TimeSpan limit;

    // From the lowest position to the highest. The last one is the tail of the last reading.
    private readonly List<(StreamPosition Position, TimeSpan SeenAt)> tails = [];

    private TimeSpan lastReading;

    public EngineLateness(SyncTimings timings)
    {
        limit = 2 * timings.StoreCheckInterval;
    }

    public void AddReading(StreamPosition tail, TimeSpan time)
    {
        lastReading = time;

        // The stream started again, or it is the stream of another Redis.
        if (tails.Count > 0 && tail < tails[^1].Position)
            tails.Clear();
        if (tails.Count > 0 && tail == tails[^1].Position)
            return;

        if (tails.Count == MaxTails)
            tails.RemoveAt(0);
        tails.Add((tail, time));
    }

    // The age at the last reading of the first tail above the position. An engine that is new counts from the time it was first seen.
    // When that tail is gone, the oldest one that is left counts.
    public TimeSpan AgeOf(StreamPosition position, TimeSpan firstSeen)
    {
        var index = tails.FindIndex(tail => tail.Position > position);
        if (index < 0)
            return TimeSpan.Zero;

        var since = tails[index].SeenAt;
        if (since < firstSeen)
            since = firstSeen;

        return lastReading - since;
    }

    // One key that comes late gives one age above the limit, so an engine is late only after two readings in a row.
    public bool IsLate(TimeSpan previousAge, TimeSpan age) => previousAge > limit && age > limit;

    // Takes out the tails that no engine needs. The last tail stays, so the next reading can compare with it.
    public void RemoveUpTo(StreamPosition lowestPosition)
    {
        var needed = tails.FindIndex(tail => tail.Position > lowestPosition);
        if (needed < 0)
            needed = tails.Count - 1;
        if (needed > 0)
            tails.RemoveRange(0, needed);
    }
}
