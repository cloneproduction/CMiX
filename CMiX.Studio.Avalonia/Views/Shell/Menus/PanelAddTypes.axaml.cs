// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Menus;

namespace CMiX.Studio.Avalonia.Views.Shell.Menus;

// The types that the user can add, in a grouped search list. A pick adds the type to the PrefabManager of the DataContext.
public partial class PanelAddTypes : UserControl
{
    public static readonly StyledProperty<Type> PanelOwnerProperty =
        AvaloniaProperty.Register<PanelAddTypes, Type>(nameof(PanelOwner));

    public Type PanelOwner
    {
        get => GetValue(PanelOwnerProperty);
        set => SetValue(PanelOwnerProperty, value);
    }

    public static readonly StyledProperty<Type> InterfaceProperty =
        AvaloniaProperty.Register<PanelAddTypes, Type>(nameof(Interface));

    public Type Interface
    {
        get => GetValue(InterfaceProperty);
        set => SetValue(InterfaceProperty, value);
    }

    static PanelAddTypes()
    {
        PanelOwnerProperty.Changed.AddClassHandler<PanelAddTypes>((panel, e) => panel.Discover());
        InterfaceProperty.Changed.AddClassHandler<PanelAddTypes>((panel, e) => panel.Discover());
    }

    private readonly CategoryToneConverter tone = new();

    public PanelAddTypes()
    {
        InitializeComponent();
        list.KindIconKey = PanelAdd.IconKeyOf;
        list.KindIconBrush = kind => PanelAdd.IconBrushOf(tone, kind);
        list.Picked += OnPicked;
        MenuAnchor.SetIsAnchor(list.SearchField, true);
    }

    // For the tests.
    internal ListGroupedSearch List => list;

    // The groups are built again each time the popup shows, so the Recent group holds the last adds.
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Discover();
    }

    private void Discover()
    {
        IReadOnlyList<Type> types;
        if (PanelOwner is not null)
            types = AddableTypes.ForOwner(PanelOwner);
        else if (Interface is not null)
            types = AddableTypes.ForInterface(Interface);
        else
            return;

        list.Groups = PanelAdd.WithRecentFirst(AddableTypes.GroupsOf(types), PanelAdd.RecentAddsOf(this), IdOf);
    }

    private static string? IdOf(PickerItem item)
    {
        if (item.Value is Type type)
            return TreeAddIds.ForType(type);

        return null;
    }

    private void OnPicked(object? sender, PickerPickedEventArgs e)
    {
        if (DataContext is PrefabManager manager && e.Item.Value is Type type)
        {
            PanelAdd.RecentAddsOf(this)?.Remember(TreeAddIds.ForType(type));
            manager.AddItemCommand.Execute(type);
        }
    }
}
