// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Tests.Support;

// A time provider whose timestamp moves only when a test advances it. One tick is one frame of the frequency.
internal sealed class ManualTimeProvider : TimeProvider
{
    private readonly long frequency;
    private long timestamp;

    public ManualTimeProvider(long frequency)
    {
        this.frequency = frequency;
    }

    public override long TimestampFrequency => frequency;

    public override long GetTimestamp() => timestamp;

    public void Advance(long ticks) => timestamp += ticks;
}
