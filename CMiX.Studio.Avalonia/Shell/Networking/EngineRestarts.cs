// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Networking.Sync.Peers;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// Finds the line that an engine had before its restart. A restarted engine has the same name and machine, and a new PeerID.
internal sealed class EngineRestarts
{
    // With more, the Studio forgets the engine that was removed first.
    internal const int MaxRemoved = 100;

    private readonly EngineList engines;
    private readonly SyncTimings timings;

    // The lost engines that the user removed, the oldest first.
    private readonly List<EngineRow> removed = [];

    public EngineRestarts(EngineList engines, SyncTimings timings)
    {
        this.engines = engines;
        this.timings = timings;
    }

    public void Remember(EngineRow row)
    {
        removed.Add(row);
        if (removed.Count > MaxRemoved)
            removed.RemoveAt(0);
    }

    public void Clear() => removed.Clear();

    // The line that the engine left in the list, else the line that the user removed, else null.
    public EngineRow? FindLine(PeerInfo engine)
    {
        var left = engines.Rows.Where(row => !engines.IsInLastReading(row) && row.IsSameEngine(engine.Name, engine.Host)).MaxBy(row => row.LastSeenAt);
        return left ?? TakeRemoved(engine);
    }

    private EngineRow? TakeRemoved(PeerInfo engine)
    {
        var row = removed.FindLast(row => row.IsSameEngine(engine.Name, engine.Host));
        if (row is not null)
            removed.Remove(row);

        return row;
    }

    // The key of an engine that restarted fast ends after the new engine came. The new line stays.
    public void RemoveOldLines()
    {
        foreach (var row in engines.Rows.ToList())
        {
            if (!engines.IsInLastReading(row) && engines.Rows.Any(other => other != row && IsRestart(row, other)))
                engines.Rows.Remove(row);
        }
    }

    // The old key lives on for its time to live, and the reading after its end can be one interval later.
    // Two engines that run together for longer are two engines.
    public bool IsRestart(EngineRow old, EngineRow next)
    {
        if (!next.IsSameEngine(old.Name, old.Host))
            return false;
        if (next.AppearedAt < old.AppearedAt || next.AppearedAt > old.LastSeenAt)
            return false;

        return old.LastSeenAt - next.AppearedAt <= timings.PeerTimeToLive + timings.StoreCheckInterval;
    }
}
