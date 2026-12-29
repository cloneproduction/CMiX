// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tests.Performance;

// What a piece of work takes from the UI thread.
internal readonly record struct FrameCost(TimeSpan Time, int Collections, long Bytes)
{
    public static FrameCost operator +(FrameCost left, FrameCost right) =>
        new(left.Time + right.Time, left.Collections + right.Collections, left.Bytes + right.Bytes);

    public static FrameCost operator -(FrameCost left, FrameCost right) =>
        new(left.Time - right.Time, left.Collections - right.Collections, left.Bytes - right.Bytes);
}
