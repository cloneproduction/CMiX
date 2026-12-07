// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Media;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Views.Controls.Layer
{
    // The section that lists the modifiers or the filters of an item and adds one: the modifiers from PanelAddTypes,
    // the filters from the Add panel of the window (ListCardModifier.AddPanelInterface).
    // The theme binds Manager to ModifierManager and IsExpanded to ModifierManagerIsExpanded of the DataContext.
    // Content shows an extra PanelAddTypes below the first, for example the generic Entity modifiers of TextEntity.
    public class SectionEntityModifiers : ContentControl
    {
        public static readonly StyledProperty<string> HeaderProperty =
            AvaloniaProperty.Register<SectionEntityModifiers, string>(nameof(Header), "Modifiers");

        public string Header
        {
            get => GetValue(HeaderProperty);
            set => SetValue(HeaderProperty, value);
        }

        public static readonly StyledProperty<string> IconKeyProperty =
            AvaloniaProperty.Register<SectionEntityModifiers, string>(nameof(IconKey), "Modifier");

        public string IconKey
        {
            get => GetValue(IconKeyProperty);
            set => SetValue(IconKeyProperty, value);
        }

        public static readonly StyledProperty<IBrush> IconBrushProperty =
            AvaloniaProperty.Register<SectionEntityModifiers, IBrush>(nameof(IconBrush));

        public IBrush IconBrush
        {
            get => GetValue(IconBrushProperty);
            set => SetValue(IconBrushProperty, value);
        }

        // The text of the add button.
        public static readonly StyledProperty<string> CaptionProperty =
            AvaloniaProperty.Register<SectionEntityModifiers, string>(nameof(Caption), "Add Modifier");

        public string Caption
        {
            get => GetValue(CaptionProperty);
            set => SetValue(CaptionProperty, value);
        }

        // The kind of the items. The add button shows its icon after the plus.
        public static readonly StyledProperty<TreeCategory> CategoryProperty =
            AvaloniaProperty.Register<SectionEntityModifiers, TreeCategory>(nameof(Category), TreeCategory.Modifier);

        public TreeCategory Category
        {
            get => GetValue(CategoryProperty);
            set => SetValue(CategoryProperty, value);
        }

        // The ModifierManager that the section lists.
        public static readonly StyledProperty<object> ManagerProperty =
            AvaloniaProperty.Register<SectionEntityModifiers, object>(nameof(Manager));

        public object Manager
        {
            get => GetValue(ManagerProperty);
            set => SetValue(ManagerProperty, value);
        }

        public static readonly StyledProperty<bool> IsExpandedProperty =
            AvaloniaProperty.Register<SectionEntityModifiers, bool>(nameof(IsExpanded), true, defaultBindingMode: BindingMode.TwoWay);

        public bool IsExpanded
        {
            get => GetValue(IsExpandedProperty);
            set => SetValue(IsExpandedProperty, value);
        }

        // PanelAddTypes lists the types that fit this owner.
        public static readonly StyledProperty<Type> PanelOwnerProperty =
            AvaloniaProperty.Register<SectionEntityModifiers, Type>(nameof(PanelOwner));

        public Type PanelOwner
        {
            get => GetValue(PanelOwnerProperty);
            set => SetValue(PanelOwnerProperty, value);
        }

        // The Add panel of the window lists the types that implement this interface, one row per category, when PanelOwner is not set.
        public static readonly StyledProperty<Type> InterfaceProperty =
            AvaloniaProperty.Register<SectionEntityModifiers, Type>(nameof(Interface));

        public Type Interface
        {
            get => GetValue(InterfaceProperty);
            set => SetValue(InterfaceProperty, value);
        }
    }
}
