// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tests.Performance;

// The numbers of the frames of one scene.
internal sealed record FrameResult
{
    public required int Frames { get; init; }
    public required TimeSpan Median { get; init; }
    public required TimeSpan Slowest { get; init; }
    public required int FramesOverLimit { get; init; }
    public required int Collections { get; init; }
    public required long BytesPerFrame { get; init; }

    // The mean time of the first 10 % and of the last 10 % of the frames.
    public required TimeSpan First { get; init; }
    public required TimeSpan Last { get; init; }

    // These two hold the same actions when the first and the last cycle are the same case.
    public required TimeSpan FirstCycle { get; init; }
    public required TimeSpan LastCycle { get; init; }
}
