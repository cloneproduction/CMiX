// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.Prefabs;

namespace CMiX.Foundation.Undo;

// Owns the removed item while the command is on a stack, and releases it when the stack drops the command.
public class RemoveItemUndoCommand : ItemListUndoCommand, IDisposable
{
    private readonly IControl _item;
    private int _index;

    public RemoveItemUndoCommand(IItemList list, IControl item) : base(list)
    {
        _item = item;
        list.HoldItem(item);
    }

    protected override void Change()
    {
        _index = List.IndexOf(_item);
        List.RemoveItem(_item);
    }

    // A peer can change the list after the step. An index outside the list would stop each later undo.
    protected override void ChangeBack()
    {
        if (_index >= 0)
            List.InsertItem(_item, Math.Min(_index, List.Count));
    }

    public void Dispose()
    {
        List.ReleaseItem(_item);
    }
}
