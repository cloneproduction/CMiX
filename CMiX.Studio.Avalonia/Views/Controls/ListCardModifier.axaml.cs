// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Popups;
using CMiX.UI.VisualTree;

namespace CMiX.Studio.Avalonia.Views.Controls
{
    public partial class ListCardModifier : UserControl
    {
        public ListCardModifier()
        {
            InitializeComponent();
            cards.CardPrepared += (_, card) => PrefabRowMenu.AttachToCard(card, RowMenuKind.Slot);
        }

        public static readonly StyledProperty<Control?> AddContentProperty =
            LogicalPanelContent.Register<ListCardModifier>(nameof(AddContent));
        public Control? AddContent
        {
            get => GetValue(AddContentProperty);
            set => SetValue(AddContentProperty, value);
        }

        public static readonly StyledProperty<string> CaptionProperty =
            AvaloniaProperty.Register<ListCardModifier, string>(nameof(Caption));
        public string Caption
        {
            get => GetValue(CaptionProperty);
            set => SetValue(CaptionProperty, value);
        }

        // The kind of the items. The add button shows its icon and its tone after the plus.
        public static readonly StyledProperty<TreeCategory?> CategoryProperty =
            AvaloniaProperty.Register<ListCardModifier, TreeCategory?>(nameof(Category));
        public TreeCategory? Category
        {
            get => GetValue(CategoryProperty);
            set => SetValue(CategoryProperty, value);
        }

        // Forwarded onto each item's Card; see Card.PanelBackground for why a
        // null value here is safe (it simply leaves the item's default theme color untouched).
        public static readonly StyledProperty<IBrush> PanelBackgroundProperty =
            AvaloniaProperty.Register<ListCardModifier, IBrush>(nameof(PanelBackground));
        public IBrush PanelBackground
        {
            get => GetValue(PanelBackgroundProperty);
            set => SetValue(PanelBackgroundProperty, value);
        }

        // The add popup of the modifier panels stays open when the pointer goes away. A press outside it, a click on a modifier
        // and the toggle close it (see TogglePopup.ClosesOnPointerAway). Set it to true for a panel that should close like the others.
        public static readonly StyledProperty<bool> AddClosesOnPointerAwayProperty =
            AvaloniaProperty.Register<ListCardModifier, bool>(nameof(AddClosesOnPointerAway), false);

        public bool AddClosesOnPointerAway
        {
            get => GetValue(AddClosesOnPointerAwayProperty);
            set => SetValue(AddClosesOnPointerAwayProperty, value);
        }

        // The distance of the pointer from the popup and the toggle, in pixels, that closes the add popup. The default is the one of ListCard.
        public static readonly StyledProperty<double> AddPointerAwayDistanceProperty =
            ListCard.AddPointerAwayDistanceProperty.AddOwner<ListCardModifier>();

        public double AddPointerAwayDistance
        {
            get => GetValue(AddPointerAwayDistanceProperty);
            set => SetValue(AddPointerAwayDistanceProperty, value);
        }
    }
}
