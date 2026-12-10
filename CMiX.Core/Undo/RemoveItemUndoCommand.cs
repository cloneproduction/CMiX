// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs.Managers;

namespace CMiX.Core.Undo
{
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

        protected override void Change() => _index = List.RemoveItem(_item);

        protected override void ChangeBack() => List.InsertItem(_item, _index);

        public void Dispose()
        {
            List.ReleaseItem(_item);
        }
    }
}
