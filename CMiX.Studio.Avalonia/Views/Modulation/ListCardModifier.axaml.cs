// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.Studio.Avalonia.Views.Presets;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.VisualTree;

namespace CMiX.Studio.Avalonia.Views.Modulation
{
    // The add button of the list opens the popup of AddContent, or the Add panel of the window with the types of AddPanelInterface.
    public partial class ListCardModifier : UserControl
    {
        static ListCardModifier()
        {
            AddContentProperty.Changed.AddClassHandler<ListCardModifier>((list, e) => list.UpdateAddContent());
            AddPanelInterfaceProperty.Changed.AddClassHandler<ListCardModifier>((list, e) => list.UpdateAddContent());
        }

        public ListCardModifier()
        {
            InitializeComponent();
            cards.CardPrepared += (_, card) => ContextMenuPrefab.AttachToCard(card, EntryMenuKind.Slot);
            cards.AddRequested += OnAddRequested;
        }

        public static readonly StyledProperty<Control?> AddContentProperty =
            LogicalPanelContent.Register<ListCardModifier>(nameof(AddContent));
        public Control? AddContent
        {
            get => GetValue(AddContentProperty);
            set => SetValue(AddContentProperty, value);
        }

        // The interface of the types that the add button offers in the Add panel of the window, one row per category.
        // Set, it replaces AddContent: the list shows a button in place of the toggle.
        public static readonly StyledProperty<Type?> AddPanelInterfaceProperty =
            AvaloniaProperty.Register<ListCardModifier, Type?>(nameof(AddPanelInterface));
        public Type? AddPanelInterface
        {
            get => GetValue(AddPanelInterfaceProperty);
            set => SetValue(AddPanelInterfaceProperty, value);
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

        // The background of the Card of each item. Null keeps the theme color of the card.
        public static readonly StyledProperty<IBrush> PanelBackgroundProperty =
            AvaloniaProperty.Register<ListCardModifier, IBrush>(nameof(PanelBackground));
        public IBrush PanelBackground
        {
            get => GetValue(PanelBackgroundProperty);
            set => SetValue(PanelBackgroundProperty, value);
        }

        // The add popup of the modifier panels stays open when the pointer goes away. A press outside it, a click on a modifier
        // and the toggle close it (see PopupClose.ClosesOnPointerAway). Set it to true for a panel that should close like the others.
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

        // The preset selectors of the cards find their list through PresetList.Manager.
        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            PresetList.SetManager(this, DataContext as PrefabManager);
        }

        private void UpdateAddContent()
        {
            if (AddPanelInterface is not null)
            {
                cards.AddContent = null;
                return;
            }

            cards.AddContent = AddContent;
        }

        // Opens the Add panel of the window on the pressed button, with the caption as its title and one row per category.
        // A pick adds the type to the manager of the list as one undo step.
        private void OnAddRequested(object? sender, RoutedEventArgs e)
        {
            if (e.Source is not Control button || AddPanelInterface is not { } interfaceType || DataContext is not PrefabManager manager)
                return;

            if (PanelAdd.Of(button) is not { } panel)
                return;

            var categories = TreeAddCatalogue.CategoryEntries(AddableTypes.ForInterface(interfaceType), FilterCategoryAttribute.Of, TreeCategory.Filter, type => AddOf(manager, type));
            var group = new TreeAddGroup("group.add-" + TreeCategories.Label(TreeCategory.Filter, 1).ToLowerInvariant(), string.Empty, TreeCategory.Filter, categories);
            panel.Open(PopupPlace.UnderCursor, PopupAnchor.Button(button), new[] { group }, new PanelAddOptions(Caption));
        }

        private static TreeAdd AddOf(PrefabManager manager, Type type) =>
            new(TreeAddIds.ForType(type), AddableTypes.LabelOf(type), () => manager.AddItemCommand.Execute(type), TreeCategory.Filter, Enabled: true);
    }
}
