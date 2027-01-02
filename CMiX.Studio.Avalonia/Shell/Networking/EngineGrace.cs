// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using CMiX.Foundation.Networking.Sync;
using CMiX.Foundation.Networking.Sync.Store;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// The time that the engines have to come back after an outage of Redis, before they are lost.
internal sealed class EngineGrace
{
    private readonly SyncTimings timings;

    // True from a lost connection to the next reading.
    private bool isConnectionLost;

    // An engine that is not in a reading before this time can still come back.
    private TimeSpan end;

    public EngineGrace(SyncTimings timings)
    {
        this.timings = timings;
    }

    // The engine connects again, waits for its next write and writes its key. Then the Studio reads it.
    public static TimeSpan LengthOf(SyncTimings timings)
    {
        var write = timings.StoreCheckInterval + RedisSyncStore.CommandTimeout;
        var reading = timings.StoreCheckInterval;
        return RedisSyncStore.ReconnectTime + write + reading;
    }

    public void MarkConnectionLost() => isConnectionLost = true;

    // In a pause that is too long, a key can end between two writes.
    public bool IsAfterOutage(TimeSpan now, TimeSpan? lastReading)
    {
        if (isConnectionLost)
            return true;

        return lastReading is { } last && now - last > timings.PeerTimeToLive - timings.StoreCheckInterval;
    }

    public void Start(TimeSpan now)
    {
        isConnectionLost = false;
        end = now + LengthOf(timings);
    }

    public bool IsRunning(TimeSpan now) => now < end;

    public void Clear()
    {
        isConnectionLost = false;
        end = TimeSpan.Zero;
    }
}
