// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Foundation.Networking.Sync.Peers;

// The numbers that an engine writes in its key. A number is null when the engine cannot read it.
public sealed record EngineReport
{
    public bool IsPrimary { get; init; }
    public double? FramesPerSecond { get; init; }

    // In milliseconds.
    public double? SlowestFrame { get; init; }

    public double? GpuPercent { get; init; }

    // In bytes.
    public long? VramUsed { get; init; }

    // In bytes.
    public long? VramTotal { get; init; }

    public double? CpuPercent { get; init; }
}
