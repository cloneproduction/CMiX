// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Prefabs;

// The edits of an item in its list, for the tree and the entry menu. Each edit is one undo step. A move keeps the selection.
public static class ListEdit
{
    public static bool CanMoveItemUp(TargetPlace place) => place.List.CanMoveItemUp(place.Item);

    public static bool CanMoveItemDown(TargetPlace place) => place.List.CanMoveItemDown(place.Item);

    public static void MoveItemUp(TargetPlace place) => place.List.Edits.MoveItemUp(place.Item);

    public static void MoveItemDown(TargetPlace place) => place.List.Edits.MoveItemDown(place.Item);

    public static void MoveItemToTop(TargetPlace place) => place.List.Edits.MoveItemTo(place.Item, 0);

    public static void MoveItemToBottom(TargetPlace place) => place.List.Edits.MoveItemTo(place.Item, place.List.ManagerData.Items.Count - 1);

    public static void DuplicateItem(TargetPlace place) => place.List.Edits.DuplicateItem(place.Item);

    public static void RemoveItem(TargetPlace place) => place.List.Edits.RemoveItem(place.Item);
}
