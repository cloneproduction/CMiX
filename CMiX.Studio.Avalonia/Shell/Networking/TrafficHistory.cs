// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// The messages of each of the last seconds, in one direction. The owner gives the count of all the messages at each second.
public sealed class TrafficHistory
{
    public const int Seconds = 60;

    private long lastCount;

    // The newest second is the last value. Each second gives a new list, so a graph sees the change.
    public IReadOnlyList<double> Values { get; private set; } = [];

    // The messages of the newest second.
    public long PerSecond { get; private set; }

    // A count that goes down comes from a new peer, so it says nothing of this second.
    public void AddSecond(long count)
    {
        PerSecond = 0;
        if (count > lastCount)
            PerSecond = count - lastCount;

        lastCount = count;
        Values = Values.Append(PerSecond).TakeLast(Seconds).ToArray();
    }

    // Forgets the seconds. The next second counts from here.
    public void Restart(long count)
    {
        lastCount = count;
        PerSecond = 0;
        Values = [];
    }
}
