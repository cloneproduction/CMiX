// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tests.Performance;

// The numbers of one measured action. The collections are the sum of all the calls.
internal sealed record MeasureResult
{
    public required int Calls { get; init; }
    public required TimeSpan Median { get; init; }
    public required TimeSpan Percentile95 { get; init; }
    public required TimeSpan Slowest { get; init; }
    public required int Collections { get; init; }
    public required long BytesPerCall { get; init; }
}
