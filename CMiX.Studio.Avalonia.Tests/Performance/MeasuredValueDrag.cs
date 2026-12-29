// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using CMiX.Foundation;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// One drag that changes a value in the inspector.
internal sealed class MeasuredValueDrag
{
    // The part that moves, for example "the color disc".
    public required string Name { get; init; }

    // The item that the inspector shows.
    public required IControl Item { get; init; }

    // Gives the value that it has before the press.
    public required Action TakeBack { get; init; }

    // The place of the pointer in the window at the start of the path. It also opens the popup that holds the part.
    public required Func<Point> Start { get; init; }

    // The place of the pointer after this number of moves, from the start of the path.
    public required Func<int, Vector> Path { get; init; }

    // The value in the project.
    public required Func<object> Value { get; init; }

    // True when the part shows the value of the project.
    public required Func<bool> Shows { get; init; }
}
