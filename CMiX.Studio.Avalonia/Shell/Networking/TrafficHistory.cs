// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// The edits that the Studio sent in each of the last seconds. The owner gives the count of all the sent edits at each second.
public sealed class TrafficHistory
{
    public const int Seconds = 60;

    private long lastSent;

    // The newest second is the last value. Each second gives a new list, so a graph sees the change.
    public IReadOnlyList<double> Values { get; private set; } = [];

    // The edits of the newest second.
    public long PerSecond { get; private set; }

    // A count that goes down comes from a new peer, so it says nothing of this second.
    public void AddSecond(long sent)
    {
        PerSecond = 0;
        if (sent > lastSent)
            PerSecond = sent - lastSent;

        lastSent = sent;
        Values = Values.Append(PerSecond).TakeLast(Seconds).ToArray();
    }

    // Forgets the seconds. The next second counts from here.
    public void Restart(long sent)
    {
        lastSent = sent;
        PerSecond = 0;
        Values = [];
    }
}
