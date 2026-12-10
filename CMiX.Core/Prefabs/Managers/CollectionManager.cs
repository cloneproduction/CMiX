// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;

namespace CMiX.Core.Prefabs.Managers
{
    public class CollectionManager
    {
        public CollectionManager(ManagerData managerData,
                                 ControlRepository controlRepository,
                                 ControlFactory controlFactory)
        {
            ManagerData = managerData;
            ControlRepository = controlRepository;
            _controlFactory = controlFactory;
        }

        public ManagerData ManagerData { get; }

        // True when the whole list is hidden. The manager of the list gives it (see PrefabManager.Hidden). It is null until then.
        public BaseControls.GenericValue<bool> Hidden { get; set; }

        // The item that this list is a part of (see ItemIds). It is null for a list of no item.
        public IControl Owner { get; set; }

        public ControlRepository ControlRepository { get; }
        private readonly ControlFactory _controlFactory;

        public void ClearItems()
        {
            foreach (var item in ManagerData.Items.ToList())
                RemoveAndRelease(item);
        }

        private void AddControlToCollection(IControl control)
        {
            ControlRepository.AddControl(control, this);
            ManagerData.Insert(ManagerData.Items.Count, control);
        }

        public void AddItemFromModel(IControlModel controlModel)
        {
            var control = CreateOrReuse(controlModel);
            AddControlToCollection(control);
        }

        // Managers can share one control. A model with the ID of a known control gives back that control.
        private IControl CreateOrReuse(IControlModel controlModel)
        {
            IControl existing = null;
            if (controlModel is IItemModel item && item.ID != Guid.Empty)
                existing = ControlRepository.GetControl(item.ID);

            return existing ?? _controlFactory.Create(controlModel);
        }

        public void InsertItem(IControl control, int index)
        {
            ControlRepository.AddControl(control, this);
            ManagerData.Insert(index, control);
        }

        // The index is kept inside the list, so a stale index from a peer cannot throw.
        public void InsertItem(IControlModel controlModel, int index)
        {
            var control = CreateOrReuse(controlModel);
            InsertItem(control, Math.Clamp(index, 0, ManagerData.Items.Count));
        }

        public void Select(Guid controlID) => ManagerData.Select(ControlRepository.GetControl(controlID));

        public void LoadItem(IControlModel controlModel)
        {
            var control = CreateOrReuse(controlModel);
            ControlRepository.AddControl(control, this);
            ManagerData.Items.Add(control);
        }

        private int RemoveFromList(IControl control)
        {
            var index = ManagerData.Remove(control);
            if (index >= 0)
                ControlRepository.RemoveControl(control, this);
            return index;
        }

        private void RemoveAndRelease(IControl control)
        {
            if (RemoveFromList(control) >= 0)
                ReleaseIfOrphaned(control);
        }

        // Releases a removed item only when no list holds it.
        internal void ReleaseIfOrphaned(IControl control)
        {
            if (control is Item item && ControlRepository.GetControl(item.ID) == null)
                item.Release();
        }

        // Not released on the undoable delete path: the RemoveItemUndoCommand owns the removed control until it is dropped.
        public int RemoveItem(IControl control) => control == null ? -1 : RemoveFromList(control);

        public void RemoveItem(Guid id)
        {
            var control = ManagerData.Items.FirstOrDefault(x => x.ID == id);
            if (control != null)
                RemoveAndRelease(control);
        }
    }
}
