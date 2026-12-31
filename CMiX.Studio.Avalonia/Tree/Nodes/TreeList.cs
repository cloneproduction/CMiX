// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Specialized;
using System.ComponentModel;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Tree.Kinds;

namespace CMiX.Studio.Avalonia.Tree.Nodes;

// One list that an entry shows. It tells the children of the entry when its items or its selected item change.
public sealed class TreeList : IDisposable
{
    private readonly TreeNodeChildren children;

    internal TreeList(TreeNodeChildren children, TreeGroup group)
    {
        this.children = children;
        Manager = group.Manager;
        OwnerItem = group.Owner;
        Group = group;
        Kind = group.GetType();
        Category = group.Category;

        Manager.ManagerData.Items.CollectionChanged += OnItemsChanged;
        Manager.ManagerData.PropertyChanged += OnManagerDataChanged;
    }

    public PrefabManager Manager { get; }

    public IControl OwnerItem { get; }

    // The kind of the list, for the rules of a drop.
    public TreeGroup Group { get; }

    // Two lists of the same kind can trade their items.
    public Type Kind { get; }

    public TreeCategory Category { get; }

    public GenericValue<bool> Hidden => Manager.Hidden;

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => children.OnListItemsChanged(this, e);

    private void OnManagerDataChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ManagerData.SelectedItem))
            children.OnListSelectedItemChanged(this);
    }

    public void Dispose()
    {
        Manager.ManagerData.Items.CollectionChanged -= OnItemsChanged;
        Manager.ManagerData.PropertyChanged -= OnManagerDataChanged;
    }
}
