// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Foundation.Prefabs;

// A list of controls that sends every change to the engine.
// When a listener throws, an insert, a remove, a move and a selection finish the change and send it before the error goes out.
public interface IItemList
{
    int Count { get; }

    IControl SelectedItem { get; }

    int SelectedIndex { get; }

    int IndexOf(IControl item);

    // Inserts the item, then sends MessageAddItem with the real index of the item.
    void InsertItem(IControl item, int index);

    // Removes the item, then sends MessageRemoveItem with the selected index.
    void RemoveItem(IControl item);

    // Moves the item, then sends MessageMoveItem.
    void Move(int oldIndex, int newIndex);

    // Selects the item at the index, then sends MessageSelectItem.
    void SelectAt(int index);

    // Clears the selection, then sends MessageClearSelection.
    void ClearSelection();

    // Adds a control from its model at the end, selects it, then sends MessageAddItem.
    void AddItemFromModel(IControlModel model);

    // Removes every item, disposes the orphans, then sends one MessageRemoveItem per item with index -1.
    void ClearItems();

    // Keeps the item until the undo step that called it calls ReleaseItem.
    void HoldItem(IControl item);

    // Releases the item when no list and no other undo step holds it.
    void ReleaseItem(IControl item);
}
