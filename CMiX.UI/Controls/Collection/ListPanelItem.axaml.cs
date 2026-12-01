// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Drag;
using CMiX.UI.Popups;

namespace CMiX.UI.Controls.Collection
{
    // A list of items with an add button under it. The application sets the ItemTemplate, usually with
    // a PanelItem. The add button opens a popup that shows AddContent. The list is reordered by the user
    // only when ReorderTarget is set. A click on the header of a card selects its item, and the card of
    // SelectedItem is selected. This works only when the PanelItem is the root of the ItemTemplate.
    public partial class ListPanelItem : UserControl
    {
        static ListPanelItem()
        {
            SelectedItemProperty.Changed.AddClassHandler<ListPanelItem>((list, e) => list.UpdateSelectedCards());
            PanelItem.HeaderClickedEvent.AddClassHandler<ListPanelItem>((list, e) => list.OnHeaderClicked(e));
        }

        public ListPanelItem()
        {
            InitializeComponent();
        }

        public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
            AvaloniaProperty.Register<ListPanelItem, IEnumerable?>(nameof(ItemsSource));

        public IEnumerable? ItemsSource
        {
            get => GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
            AvaloniaProperty.Register<ListPanelItem, IDataTemplate?>(nameof(ItemTemplate));

        public IDataTemplate? ItemTemplate
        {
            get => GetValue(ItemTemplateProperty);
            set => SetValue(ItemTemplateProperty, value);
        }

        public static readonly StyledProperty<object?> SelectedItemProperty =
            AvaloniaProperty.Register<ListPanelItem, object?>(nameof(SelectedItem), defaultBindingMode: BindingMode.TwoWay);

        public object? SelectedItem
        {
            get => GetValue(SelectedItemProperty);
            set => SetValue(SelectedItemProperty, value);
        }

        // Without a target the items cannot be reordered.
        public static readonly StyledProperty<IReorderTarget?> ReorderTargetProperty =
            AvaloniaProperty.Register<ListPanelItem, IReorderTarget?>(nameof(ReorderTarget));

        public IReorderTarget? ReorderTarget
        {
            get => GetValue(ReorderTargetProperty);
            set => SetValue(ReorderTargetProperty, value);
        }

        public static readonly StyledProperty<string> AddCaptionProperty =
            AvaloniaProperty.Register<ListPanelItem, string>(nameof(AddCaption), string.Empty);

        public string AddCaption
        {
            get => GetValue(AddCaptionProperty);
            set => SetValue(AddCaptionProperty, value);
        }

        // The kind icon of the add button, after its plus.
        public static readonly StyledProperty<string?> AddIconKeyProperty =
            AvaloniaProperty.Register<ListPanelItem, string?>(nameof(AddIconKey));

        public string? AddIconKey
        {
            get => GetValue(AddIconKeyProperty);
            set => SetValue(AddIconKeyProperty, value);
        }

        public static readonly StyledProperty<IBrush?> AddIconBrushProperty =
            AvaloniaProperty.Register<ListPanelItem, IBrush?>(nameof(AddIconBrush));

        public IBrush? AddIconBrush
        {
            get => GetValue(AddIconBrushProperty);
            set => SetValue(AddIconBrushProperty, value);
        }

        // A list that adds one kind sets AddCommand and shows a button instead of the popup.
        public static readonly StyledProperty<ICommand?> AddCommandProperty =
            AvaloniaProperty.Register<ListPanelItem, ICommand?>(nameof(AddCommand));

        public ICommand? AddCommand
        {
            get => GetValue(AddCommandProperty);
            set => SetValue(AddCommandProperty, value);
        }

        public static readonly StyledProperty<object?> AddCommandParameterProperty =
            AvaloniaProperty.Register<ListPanelItem, object?>(nameof(AddCommandParameter));

        public object? AddCommandParameter
        {
            get => GetValue(AddCommandParameterProperty);
            set => SetValue(AddCommandParameterProperty, value);
        }

        public static readonly StyledProperty<Control?> AddContentProperty =
            LogicalPanelContent.Register<ListPanelItem>(nameof(AddContent));

        public Control? AddContent
        {
            get => GetValue(AddContentProperty);
            set => SetValue(AddContentProperty, value);
        }

        // False: the add popup stays open when the pointer goes away (see TogglePopup.ClosesOnPointerAway).
        public static readonly StyledProperty<bool> AddClosesOnPointerAwayProperty =
            AvaloniaProperty.Register<ListPanelItem, bool>(nameof(AddClosesOnPointerAway), true);

        public bool AddClosesOnPointerAway
        {
            get => GetValue(AddClosesOnPointerAwayProperty);
            set => SetValue(AddClosesOnPointerAwayProperty, value);
        }

        // The distance of the pointer from the popup and the toggle, in pixels, that closes the add popup.
        public static readonly StyledProperty<double> AddPointerAwayDistanceProperty =
            AvaloniaProperty.Register<ListPanelItem, double>(nameof(AddPointerAwayDistance), PointerAwayCloser.DefaultDistance);

        public double AddPointerAwayDistance
        {
            get => GetValue(AddPointerAwayDistanceProperty);
            set => SetValue(AddPointerAwayDistanceProperty, value);
        }

        // Tells the application that the card of an item is made, so that it can attach a menu to it.
        public event EventHandler<PanelItem>? CardPrepared;

        // Does what a click on the add button does: runs AddCommand, else opens the add popup.
        public void PressAddButton()
        {
            if (AddCommand == null)
            {
                addToggle.Open();
                return;
            }

            if (AddCommand.CanExecute(AddCommandParameter))
                AddCommand.Execute(AddCommandParameter);
        }

        // True while a card of this list is dragged to a new place.
        public bool IsDragging => ListBoxReorder.IsDragging(items);

        // Only a card of this list selects its item. A card in the body of a card is not one.
        private void OnHeaderClicked(RoutedEventArgs e)
        {
            if (e.Source is not PanelItem card || card.GetVisualParent() is not ContentPresenter container)
                return;

            var index = items.IndexFromContainer(container);
            if (index < 0)
                return;

            e.Handled = true;
            SetCurrentValue(SelectedItemProperty, items.ItemFromContainer(container));
        }

        // The container makes its card only on the first measure. ApplyTemplate makes it now.
        private void OnContainerPrepared(object? sender, ContainerPreparedEventArgs e)
        {
            e.Container.ApplyTemplate();
            UpdateSelectedCard(e.Container);
            if (e.Container is ContentPresenter { Child: PanelItem card })
                CardPrepared?.Invoke(this, card);
        }

        private void UpdateSelectedCards()
        {
            foreach (var container in items.GetRealizedContainers())
                UpdateSelectedCard(container);
        }

        private void UpdateSelectedCard(Control container)
        {
            if (container is ContentPresenter { Child: PanelItem card })
                card.IsSelected = SelectedItem != null && ReferenceEquals(items.ItemFromContainer(container), SelectedItem);
        }
    }
}
