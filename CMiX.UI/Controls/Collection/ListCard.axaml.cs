// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Areas;
using CMiX.UI.Drag;
using CMiX.UI.VisualTree;

namespace CMiX.UI.Controls.Collection;

// A list of items with an add button. The application sets the ItemTemplate: its root is a Card or the place of a Card (ContentControlNearView).
// The add button opens a popup that shows AddContent, else raises AddRequested so that the owner opens what it adds.
// The list is reordered by the user only when ReorderTarget is set. A click on the header of a card selects its item, and the card of
// SelectedItem is selected. The focus follows it while it is on the header of a card.
public partial class ListCard : UserControl, IFocusTarget
{
    // A cleared container has no content any more, so the list keeps the places that it listens to.
    private readonly Dictionary<Control, ContentControlNearView> places = [];

    static ListCard()
    {
        ItemsSourceProperty.Changed.AddClassHandler<ListCard>((list, e) => list.HoldHeight());
        SelectedItemProperty.Changed.AddClassHandler<ListCard>((list, e) => list.OnSelectedItemChanged());
        Card.HeaderClickedEvent.AddClassHandler<ListCard>((list, e) => list.OnHeaderClicked(e));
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

    public static readonly StyledProperty<Control?> AddContentProperty =
        LogicalPanelContent.Register<ListCard>(nameof(AddContent), owner => owner.LogicalChildren);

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

    // Tells the application that the card of an item is made, so that it can attach a menu to it.
    public event EventHandler<Card>? CardPrepared;

    // Raised by a press on the add button of a list with no AddContent. The source is the button.
    public static readonly RoutedEvent<RoutedEventArgs> AddRequestedEvent =
        RoutedEvent.Register<ListCard, RoutedEventArgs>(nameof(AddRequested), RoutingStrategies.Bubble);

    public event EventHandler<RoutedEventArgs>? AddRequested
    {
        add => AddHandler(AddRequestedEvent, value);
        remove => RemoveHandler(AddRequestedEvent, value);
    }

    // Does what a click on the add button does: opens the add popup, else raises AddRequested.
    public void PressAddButton()
    {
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

    // One add control shows: the toggle of AddContent, else the button of AddRequested.
    private void UpdateAddControls()
    {
        addToggle.IsVisible = AddContent is not null;
        addRequestButton.IsVisible = AddContent is null && !string.IsNullOrEmpty(AddCaption);
    }

    // True while a card of this list is dragged to a new place.
    public bool IsDragging => ListBoxReorder.IsDragging(items);

    // Only a card of this list selects its item. A card in the body of a card is not one.
    private void OnHeaderClicked(RoutedEventArgs e)
    {
        if (e.Source is not Card card || ContainerOf(card) is not { } container)
            return;

        e.Handled = true;
        SetCurrentValue(SelectedItemProperty, items.ItemFromContainer(container));
    }

    // The container makes its content only on the first measure. ApplyTemplate makes it now. A place can make its card later.
    private void OnContainerPrepared(object? sender, ContainerPreparedEventArgs e)
    {
        e.Container.ApplyTemplate();
        if (PlaceIn(e.Container) is { } place && places.TryAdd(e.Container, place))
            place.CardShown += OnCardShown;
        if (CardIn(e.Container) is { } card)
            OnCardShown(this, card);
    }

    private void OnContainerClearing(object? sender, ContainerClearingEventArgs e)
    {
        if (places.Remove(e.Container, out var place))
            place.CardShown -= OnCardShown;
    }

    private void OnCardShown(object? sender, Card card)
    {
        if (ContainerOf(card) is { } container)
            UpdateSelectedCard(container);
        CardPrepared?.Invoke(this, card);
    }

    // The selected card gets the keys, also when it is not made yet. Else the first card in the window gets them, else the add control.
    public Control? FocusTarget(Control? last)
    {
        if ((last ?? HeaderOfSelectedItem()) is { } target)
            return target;

        if (Cards().FirstOrDefault(card => card.IsAttachedToVisualTree()) is { } first)
            return first.HeaderToggle;

        if (addToggle.IsVisible)
            return addToggle;

        return addRequestButton;
    }

    // False while every item is new, as in the first layout after a change of ItemsSource.
    private bool ShowsAnItem => items.GetRealizedContainers().Any(container => container.IsLoaded);

    // True when the list of the part shows an item already, so the part is of an item that the user adds, moves or opens.
    // A list in the body of a new card is as new as the card. It is not new when the place of the card was there in an earlier frame.
    internal static bool IsInAShownList(Control part)
    {
        if (part.FindAncestorOfType<ListCard>() is not { } list)
            return false;

        if (list.ShowsAnItem)
            return true;

        return list.FindAncestorOfType<Card>() is { IsLoaded: false } outer
            && outer.GetVisualParent() is not ContentControlNearView { IsLoaded: true } && IsInAShownList(outer);
    }

    // The new cards come after the first frame (ContentControlNearView). The list keeps its height until the cards near the view are in, so the
    // panel around it keeps its scroll place. ApplicationIdle is below the priority of the cards.
    private void HoldHeight()
    {
        items.MinHeight = items.Bounds.Height;
        Dispatcher.UIThread.Post(ReleaseHeight, DispatcherPriority.ApplicationIdle);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ReleaseHeight();
        base.OnDetachedFromVisualTree(e);
    }

    private void ReleaseHeight() => items.ClearValue(MinHeightProperty);

    private static ContentControlNearView? PlaceIn(Control container) => (container as ContentPresenter)?.Child as ContentControlNearView;

    private static Card? CardIn(Control container) => PlaceIn(container)?.Card ?? (container as ContentPresenter)?.Child as Card;

    private Control? ContainerOf(Card card) => items.GetRealizedContainers().FirstOrDefault(container => CardIn(container) == card);

    private IEnumerable<Card> Cards() => items.GetRealizedContainers().Select(CardIn).OfType<Card>();

    // The card of a new item is made after the change, so the focus moves later.
    private void OnSelectedItemChanged()
    {
        UpdateSelectedCards();
        Dispatcher.UIThread.Post(FocusSelectedCard, DispatcherPriority.Input);
    }

    private void FocusSelectedCard()
    {
        var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
        if (focused is null || !Cards().Any(card => ReferenceEquals(card.HeaderToggle, focused)))
            return;

        if (HeaderOfSelectedItem() is { IsFocused: false } header)
            header.Focus(NavigationMethod.Tab);
    }

    // A place makes its card first. Null when no item of the list is selected.
    private Control? HeaderOfSelectedItem()
    {
        if (items.GetRealizedContainers().FirstOrDefault(IsOfSelectedItem) is not { } container)
            return null;

        return PlaceIn(container) is { } place ? place.ShowNow() : CardIn(container)?.HeaderToggle;
    }

    private bool IsOfSelectedItem(Control container) => SelectedItem is not null && ReferenceEquals(items.ItemFromContainer(container), SelectedItem);

    private void UpdateSelectedCards()
    {
        foreach (var container in items.GetRealizedContainers())
            UpdateSelectedCard(container);
    }

    private void UpdateSelectedCard(Control container)
    {
        if (CardIn(container) is { } card)
            card.IsSelected = IsOfSelectedItem(container);
    }
}
