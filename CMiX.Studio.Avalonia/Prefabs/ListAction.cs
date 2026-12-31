// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Prefabs;

// The actions that a view can ask of a list. Each one is a command of ListCommands.
public enum ListAction
{
    AddItem,
    AddExistingItem,
    RemoveItem,
    RemoveEverywhere,
    MoveItemUp,
    MoveItemDown,
    DuplicateItem,
    ClearSelection
}
