// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tree.Drop;

// What a drop does with the item at its place.
public enum DropAction
{
    // The item leaves its list, or moves in its list.
    Move,

    // The item goes into a new scene at the place.
    MoveInNewScene,

    // The item stays in its list and the entity wears it.
    Wear,

    // The item stays and a copy goes to the place.
    Copy
}
