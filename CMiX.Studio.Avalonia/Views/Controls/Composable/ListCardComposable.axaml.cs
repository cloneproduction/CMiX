// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CMiX.Studio.Avalonia.Views.Menus;

namespace CMiX.Studio.Avalonia.Views.Controls.Composable
{
    // The items of a manager of composables as cards, then a button that adds an item of ItemType.
    public partial class ListCardComposable : UserControl
    {
        public static readonly StyledProperty<Type?> ItemTypeProperty =
            AvaloniaProperty.Register<ListCardComposable, Type?>(nameof(ItemType));

        public Type? ItemType
        {
            get => GetValue(ItemTypeProperty);
            set => SetValue(ItemTypeProperty, value);
        }

        public static readonly StyledProperty<string> AddCaptionProperty =
            AvaloniaProperty.Register<ListCardComposable, string>(nameof(AddCaption), string.Empty);

        public string AddCaption
        {
            get => GetValue(AddCaptionProperty);
            set => SetValue(AddCaptionProperty, value);
        }

        public static readonly StyledProperty<string?> IconKeyProperty =
            AvaloniaProperty.Register<ListCardComposable, string?>(nameof(IconKey));

        public string? IconKey
        {
            get => GetValue(IconKeyProperty);
            set => SetValue(IconKeyProperty, value);
        }

        public static readonly StyledProperty<IBrush?> IconBrushProperty =
            AvaloniaProperty.Register<ListCardComposable, IBrush?>(nameof(IconBrush));

        public IBrush? IconBrush
        {
            get => GetValue(IconBrushProperty);
            set => SetValue(IconBrushProperty, value);
        }

        public ListCardComposable()
        {
            InitializeComponent();
            cards.CardPrepared += (_, card) => ContextMenuPrefab.AttachToCard(card, EntryMenuKind.Composable);
        }
    }
}
