// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Menus;

namespace CMiX.Studio.Avalonia.Views.Shell.Menus;

// The types that the user can add, in the flat list of the Add panel. A pick adds the type to the PrefabManager of the DataContext.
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
        list.KindIconKey = IconKeyOf;
        list.KindIconBrush = kind => PanelAdd.IconBrushOf(tone, kind);
        list.Picked += OnPicked;
        MenuAnchor.SetIsAnchor(list.SearchField, true);
    }

    // For the tests.
    internal ListGroupedSearch List => list;

    // A list of modifiers has no kind icons.
    private static string? IconKeyOf(object? kind) => kind is TreeCategory.Modifier ? null : PanelAdd.IconKeyOf(kind);

    // The list is built again each time the popup shows, so the Recent group holds the last adds.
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

        var items = PanelAdd.ItemsOf([TreeAddCatalogue.GroupOf(types, AddItem)]).ToList();
        list.Groups = PanelAdd.WithRecentFirst(items, PanelAdd.RecentAddsOf(this));
    }

    private void OnPicked(object? sender, PickerPickedEventArgs e)
    {
        if (DataContext is not PrefabManager || e.Item.Value is not TreeAdd { Execute: { } execute } add)
            return;

        PanelAdd.RecentAddsOf(this)?.Remember(add.Id);
        execute();
    }

    private void AddItem(Type type) => ((PrefabManager)DataContext!).AddItemCommand.Execute(type);
}
