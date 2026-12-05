// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Menus;

namespace CMiX.Studio.Avalonia.Views.Panels
{
    // The types that the user can add, in a grouped search list. A pick adds the type to the PrefabManager of the DataContext.
    public partial class PanelAddTypes : UserControl
    {
        public static readonly StyledProperty<Type> PanelOwnerProperty =
            AvaloniaProperty.Register<PanelAddTypes, Type>(nameof(PanelOwner));

        public static readonly StyledProperty<Type> InterfaceProperty =
            AvaloniaProperty.Register<PanelAddTypes, Type>(nameof(Interface));

        private readonly CategoryToneConverter tone = new();

        public Type PanelOwner
        {
            get => GetValue(PanelOwnerProperty);
            set => SetValue(PanelOwnerProperty, value);
        }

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

        public PanelAddTypes()
        {
            InitializeComponent();
            list.KindIconKey = PanelAdd.IconKeyOf;
            list.KindBrush = BrushOf;
            list.Picked += OnPicked;
            MenuAnchor.SetIsAnchor(list.SearchField, true);
        }

        // For the tests.
        internal ListGroupedSearch List => list;

        private void Discover()
        {
            if (PanelOwner != null)
                list.Groups = AddableTypes.GroupsOf(AddableTypes.ForOwner(PanelOwner));
            else if (Interface != null)
                list.Groups = AddableTypes.GroupsOf(AddableTypes.ForInterface(Interface));
        }

        private void OnPicked(object? sender, PickerPickedEventArgs e)
        {
            if (DataContext is PrefabManager manager && e.Item.Value is Type type)
                manager.AddItemCommand.Execute(type);
        }

        private IBrush? BrushOf(object? kind)
        {
            if (kind is not TreeCategory category)
                return null;

            return PanelAdd.KindBrushOf(tone, category);
        }
    }
}
