// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// One action in the inspector that makes a part appear.
internal sealed class MeasuredSituation
{
    public required string Name { get; init; }

    // The item that the inspector shows.
    public required IControl Item { get; init; }

    // Hides the part again, in the model. The call has no effect when the part is hidden.
    public required Action TakeBack { get; init; }

    // Brings the pointer to the place of the click. It also opens the list or the menu that holds the entry.
    public required Action Aim { get; init; }

    public required Action Act { get; init; }

    // True when the part shows, so it is false before the action.
    public required Func<bool> Shows { get; init; }
}
