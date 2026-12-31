// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Factories;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Prefabs;

namespace CMiX.Core.Prefabs.Managers;

public class CollectionManager
{
    public CollectionManager(ManagerData managerData,
                             ControlRepository controlRepository,
                             ControlFactory controlFactory,
                             GenericValue<bool> hidden)
    {
        ManagerData = managerData;
        ControlRepository = controlRepository;
        _controlFactory = controlFactory;
        Hidden = hidden;
        UpdateHiddenId();
        managerData.IdChanged += UpdateHiddenId;
    }

    public ManagerData ManagerData { get; }

    // True when the whole list is hidden: nothing of it is drawn, and the items keep their own visibility (see VisibleItemsProcessor).
    public GenericValue<bool> Hidden { get; }

    // The ID of the hide value comes from the ID of the list, so every peer and every fresh project has the same one.
    private void UpdateHiddenId() => Hidden.ID = DerivedId.Of(ManagerData.ID, nameof(PrefabManagerModel.Hidden));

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

    // A listener that throws does not separate the list from the repository.
    public void InsertItem(IControl control, int index)
    {
        try
        {
            ControlRepository.AddControl(control, this);
        }
        finally
        {
            ManagerData.Insert(index, control);
        }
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
        if (!ManagerData.Items.Contains(control))
            return -1;

        try
        {
            return ManagerData.Remove(control);
        }
        finally
        {
            ControlRepository.RemoveControl(control, this);
        }
    }

    private void RemoveAndRelease(IControl control)
    {
        if (RemoveFromList(control) >= 0)
            ReleaseIfOrphaned(control);
    }

    // Releases a removed item only when no list holds it.
    internal void ReleaseIfOrphaned(IControl control)
    {
        if (control is Item item && ControlRepository.GetControl(item.ID) is null)
            item.Release();
    }

    // Not released on the undoable delete path: the RemoveItemUndoCommand owns the removed control until it is dropped.
    public int RemoveItem(IControl control) => control is null ? -1 : RemoveFromList(control);

    public void RemoveItem(Guid id)
    {
        var control = ManagerData.FindById(id);
        if (control is not null)
            RemoveAndRelease(control);
    }
}
