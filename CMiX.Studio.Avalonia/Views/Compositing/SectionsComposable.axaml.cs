// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;

namespace CMiX.Studio.Avalonia.Views.Compositing
{
    // The Filters and Modifiers sections of a composition or of a layer. The DataContext is the composition or the layer.
    public partial class SectionsComposable : UserControl
    {
        // The real type of the DataContext, never IComposable: the Add menu lists the modifiers that fit this type.
        public static readonly StyledProperty<Type> PanelOwnerProperty =
            AvaloniaProperty.Register<SectionsComposable, Type>(nameof(PanelOwner));

        public Type PanelOwner
        {
            get => GetValue(PanelOwnerProperty);
            set => SetValue(PanelOwnerProperty, value);
        }

        public SectionsComposable()
        {
            InitializeComponent();
        }
    }
}
