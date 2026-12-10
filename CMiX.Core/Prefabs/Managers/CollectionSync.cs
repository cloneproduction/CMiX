// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Messages;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Undo;

namespace CMiX.Core.Prefabs.Managers
{
    public class CollectionSync : IItemList
    {
        private readonly ControlMessenger _messenger;

        public CollectionSync(CollectionManager collection, ControlMessenger messenger)
        {
            Collection = collection;
            _messenger = messenger;
        }

        public CollectionManager Collection { get; }

        public int Count => Collection.ManagerData.Items.Count;

        public IControl SelectedItem => Collection.ManagerData.SelectedItem;

        public int SelectedIndex => Collection.ManagerData.SelectedIndex;

        public int IndexOf(IControl item) => Collection.ManagerData.Items.IndexOf(item);

        public void InsertItem(IControl item, int index)
        {
            Collection.InsertItem(item, index);
            SendAdd(item, IndexOf(item));
        }

        public int RemoveItem(IControl item)
        {
            var index = Collection.RemoveItem(item);
            SendRemove(item, Collection.ManagerData.SelectedIndex);
            return index;
        }

        public void Move(int oldIndex, int newIndex)
        {
            Collection.ManagerData.Move(oldIndex, newIndex);
            SendMove(oldIndex, newIndex);
        }

        public void SelectAt(int index)
        {
            Collection.ManagerData.SelectAt(index);
            SendSelect(Collection.ManagerData.SelectedItem, index);
        }

        public void ClearSelection()
        {
            Collection.ManagerData.ClearSelection();
            SendClearSelection();
        }

        public void SetPresetName(TextureFilterBase filter, string name)
        {
            filter.PresetName = name;
            SendSetPresetName(filter, name);
        }

        public void AddItemFromModel(IControlModel model)
        {
            Collection.AddItemFromModel(model);
            var item = Collection.ManagerData.SelectedItem;
            SendAdd(item, Collection.ManagerData.Items.IndexOf(item));
        }

        public void ClearItems()
        {
            var items = Collection.ManagerData.Items.ToList();
            Collection.ClearItems();
            foreach (var item in items)
                SendRemove(item, -1);
        }

        public void HoldItem(IControl item) => (item as Item)?.Hold();

        public void ReleaseItem(IControl item)
        {
            if (item is not Item held) return;
            held.EndHold();
            if (!held.IsHeld)
                Collection.ReleaseIfOrphaned(held);
        }

        private void SendAdd(IControl item, int index) =>
            _messenger.SendMessage(new MessageAddItem(Collection.ManagerData.ID, item?.ToModel(), index));

        private void SendRemove(IControl item, int selectedIndex) =>
            _messenger.SendMessage(new MessageRemoveItem(Collection.ManagerData.ID, item.ID, selectedIndex));

        private void SendMove(int oldIndex, int newIndex) =>
            _messenger.SendMessage(new MessageMoveItem(Collection.ManagerData.ID, oldIndex, newIndex));

        private void SendSelect(IControl item, int index) =>
            _messenger.SendMessage(new MessageSelectItem(Collection.ManagerData.ID, item?.ID ?? Guid.Empty, index));

        private void SendSetPresetName(IControl filter, string name) =>
            _messenger.SendMessage(new MessageSetPresetName(Collection.ManagerData.ID, filter.ID, name));

        private void SendClearSelection() =>
            _messenger.SendMessage(new MessageClearSelection(Collection.ManagerData.ID));
    }
}
