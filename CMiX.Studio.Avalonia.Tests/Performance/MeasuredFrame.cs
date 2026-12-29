// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Globalization;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// One frame of a scene: the actions that ran in it, one after the other. The cost of the frame is the sum of them.
internal sealed record MeasuredFrame(int Number, IReadOnlyList<FrameStep> Steps)
{
    public FrameCost Cost { get; } = Steps.Aggregate(default(FrameCost), (sum, step) => sum + step.Cost);

    // The slowest action comes first.
    public string Actions => string.Join(", ", Steps.OrderByDescending(step => step.Cost.Time)
        .Select(step => string.Create(CultureInfo.InvariantCulture, $"{step.Name} {step.Cost.Time.TotalMilliseconds:F1}")));
}
