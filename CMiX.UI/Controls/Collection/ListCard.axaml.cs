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
using CMiX.UI.Drag;
using CMiX.UI.Popups.Input;
using CMiX.UI.VisualTree;

namespace CMiX.UI.Controls.Collection
{
    // A list of items with an add button under it. The application sets the ItemTemplate, usually with
    // a Card. The add button runs AddCommand, else opens a popup that shows AddContent, else raises
    // AddRequested so that the owner opens what it adds. The list is reordered by the user
    // only when ReorderTarget is set. A click on the header of a card selects its item, and the card of
    // SelectedItem is selected. This works only when the Card is the root of the ItemTemplate.
    public partial class ListCard : UserControl
    {
        static ListCard()
        {
            SelectedItemProperty.Changed.AddClassHandler<ListCard>((list, e) => list.UpdateSelectedCards());
            Card.HeaderClickedEvent.AddClassHandler<ListCard>((list, e) => list.OnHeaderClicked(e));
            AddCommandProperty.Changed.AddClassHandler<ListCard>((list, e) => list.UpdateAddControls());
            AddContentProperty.Changed.AddClassHandler<ListCard>((list, e) => list.UpdateAddControls());
            AddCaptionProperty.Changed.AddClassHandler<ListCard>((list, e) => list.UpdateAddControls());
        }

        public ListCard()
        {
            InitializeComponent();
            UpdateAddControls();
        }

        public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
            AvaloniaProperty.Register<ListCard, IEnumerable?>(nameof(ItemsSource));

        public IEnumerable? ItemsSource
        {
            get => GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
            AvaloniaProperty.Register<ListCard, IDataTemplate?>(nameof(ItemTemplate));

        public IDataTemplate? ItemTemplate
        {
            get => GetValue(ItemTemplateProperty);
            set => SetValue(ItemTemplateProperty, value);
        }

        public static readonly StyledProperty<object?> SelectedItemProperty =
            AvaloniaProperty.Register<ListCard, object?>(nameof(SelectedItem), defaultBindingMode: BindingMode.TwoWay);

        public object? SelectedItem
        {
            get => GetValue(SelectedItemProperty);
            set => SetValue(SelectedItemProperty, value);
        }

        // Without a target the items cannot be reordered.
        public static readonly StyledProperty<IReorderTarget?> ReorderTargetProperty =
            AvaloniaProperty.Register<ListCard, IReorderTarget?>(nameof(ReorderTarget));

        public IReorderTarget? ReorderTarget
        {
            get => GetValue(ReorderTargetProperty);
            set => SetValue(ReorderTargetProperty, value);
        }

        public static readonly StyledProperty<string> AddCaptionProperty =
            AvaloniaProperty.Register<ListCard, string>(nameof(AddCaption), string.Empty);

        public string AddCaption
        {
            get => GetValue(AddCaptionProperty);
            set => SetValue(AddCaptionProperty, value);
        }

        // The kind icon of the add button, after its plus.
        public static readonly StyledProperty<string?> AddIconKeyProperty =
            AvaloniaProperty.Register<ListCard, string?>(nameof(AddIconKey));

        public string? AddIconKey
        {
            get => GetValue(AddIconKeyProperty);
            set => SetValue(AddIconKeyProperty, value);
        }

        public static readonly StyledProperty<IBrush?> AddIconBrushProperty =
            AvaloniaProperty.Register<ListCard, IBrush?>(nameof(AddIconBrush));

        public IBrush? AddIconBrush
        {
            get => GetValue(AddIconBrushProperty);
            set => SetValue(AddIconBrushProperty, value);
        }

        // A list that adds one kind sets AddCommand and shows a button instead of the popup.
        public static readonly StyledProperty<ICommand?> AddCommandProperty =
            AvaloniaProperty.Register<ListCard, ICommand?>(nameof(AddCommand));

        public ICommand? AddCommand
        {
            get => GetValue(AddCommandProperty);
            set => SetValue(AddCommandProperty, value);
        }

        public static readonly StyledProperty<object?> AddCommandParameterProperty =
            AvaloniaProperty.Register<ListCard, object?>(nameof(AddCommandParameter));

        public object? AddCommandParameter
        {
            get => GetValue(AddCommandParameterProperty);
            set => SetValue(AddCommandParameterProperty, value);
        }

        public static readonly StyledProperty<Control?> AddContentProperty =
            LogicalPanelContent.Register<ListCard>(nameof(AddContent));

        public Control? AddContent
        {
            get => GetValue(AddContentProperty);
            set => SetValue(AddContentProperty, value);
        }

        // False: the add popup stays open when the pointer goes away (see PopupClose.ClosesOnPointerAway).
        public static readonly StyledProperty<bool> AddClosesOnPointerAwayProperty =
            AvaloniaProperty.Register<ListCard, bool>(nameof(AddClosesOnPointerAway), true);

        public bool AddClosesOnPointerAway
        {
            get => GetValue(AddClosesOnPointerAwayProperty);
            set => SetValue(AddClosesOnPointerAwayProperty, value);
        }

        // The distance of the pointer from the popup and the toggle, in pixels, that closes the add popup.
        public static readonly StyledProperty<double> AddPointerAwayDistanceProperty =
            AvaloniaProperty.Register<ListCard, double>(nameof(AddPointerAwayDistance), PointerAwayCloser.DefaultDistance);

        public double AddPointerAwayDistance
        {
            get => GetValue(AddPointerAwayDistanceProperty);
            set => SetValue(AddPointerAwayDistanceProperty, value);
        }

        // Tells the application that the card of an item is made, so that it can attach a menu to it.
        public event EventHandler<Card>? CardPrepared;

        // Raised by a press on the add button of a list with no AddCommand and no AddContent. The source is the button.
        public static readonly RoutedEvent<RoutedEventArgs> AddRequestedEvent =
            RoutedEvent.Register<ListCard, RoutedEventArgs>(nameof(AddRequested), RoutingStrategies.Bubble);

        public event EventHandler<RoutedEventArgs>? AddRequested
        {
            add => AddHandler(AddRequestedEvent, value);
            remove => RemoveHandler(AddRequestedEvent, value);
        }

        // Does what a click on the add button does: runs AddCommand, else opens the add popup, else raises AddRequested.
        public void PressAddButton()
        {
            if (AddCommand is not null)
            {
                if (AddCommand.CanExecute(AddCommandParameter))
                    AddCommand.Execute(AddCommandParameter);
                return;
            }

            if (AddContent is not null)
            {
                addToggle.Open();
                return;
            }

            RaiseAddRequested();
        }

        private void OnAddRequestClick(object? sender, RoutedEventArgs e) => RaiseAddRequested();

        // The event bubbles from the button, so its source is the button.
        private void RaiseAddRequested() => addRequestButton.RaiseEvent(new RoutedEventArgs(AddRequestedEvent));

        // One add control shows: the button of AddCommand, else the toggle of AddContent, else the button of AddRequested.
        private void UpdateAddControls()
        {
            addButton.IsVisible = AddCommand is not null;
            addToggle.IsVisible = AddCommand is null && AddContent is not null;
            addRequestButton.IsVisible = AddCommand is null && AddContent is null && !string.IsNullOrEmpty(AddCaption);
        }

        // True while a card of this list is dragged to a new place.
        public bool IsDragging => ListBoxReorder.IsDragging(items);

        // Only a card of this list selects its item. A card in the body of a card is not one.
        private void OnHeaderClicked(RoutedEventArgs e)
        {
            if (e.Source is not Card card || card.GetVisualParent() is not ContentPresenter container)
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
            if (e.Container is ContentPresenter { Child: Card card })
                CardPrepared?.Invoke(this, card);
        }

        private void UpdateSelectedCards()
        {
            foreach (var container in items.GetRealizedContainers())
                UpdateSelectedCard(container);
        }

        private void UpdateSelectedCard(Control container)
        {
            if (container is ContentPresenter { Child: Card card })
                card.IsSelected = SelectedItem is not null && ReferenceEquals(items.ItemFromContainer(container), SelectedItem);
        }
    }
}
