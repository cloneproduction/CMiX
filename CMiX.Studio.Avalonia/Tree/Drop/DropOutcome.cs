// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;

namespace CMiX.Studio.Avalonia.Tree.Drop;

public sealed record DropOutcome(bool Moved, IReadOnlyList<IPrefab> Blocking)
{
    public static DropOutcome None { get; } = new(false, []);

    // The copy that the drop made. Null for a drop that makes no copy.
    public IControl? Copy { get; init; }

    // The scene that the drop made around the item. Null for a drop that makes no scene.
    public IControl? NewScene { get; init; }

    // The text of a refusal that names no blocking item. Null for every other outcome.
    public string? Reason { get; init; }

    public static DropOutcome From(MoveResult result) =>
        new(result.Moved, result.Blocking);
}
