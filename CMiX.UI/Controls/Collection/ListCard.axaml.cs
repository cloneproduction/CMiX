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

// A list of items with an add button under it. The application sets the ItemTemplate, usually with
// a Card. The add button opens a popup that shows AddContent, else raises
// AddRequested so that the owner opens what it adds. The list is reordered by the user
// only when ReorderTarget is set. A click on the header of a card selects its item, and the card of
// SelectedItem is selected. The focus follows it while it is on the header of a card. This works only when the Card is the root of the ItemTemplate.
public partial class ListCard : UserControl, IFocusTarget
{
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

    // With no selected card, the first card gets the keys. With no card, the add control gets them.
    public Control? FocusTarget(Control? last)
    {
        if (last is not null)
            return last;

        var current = Cards().FirstOrDefault(card => card.IsSelected) ?? Cards().FirstOrDefault();
        if (current is not null)
            return current.HeaderToggle;

        if (addToggle.IsVisible)
            return addToggle;

        return addRequestButton;
    }

    // False while every card is new, as in the first layout after a change of ItemsSource.
    private bool ShowsACard => Cards().Any(card => card.IsLoaded);

    // True when the list of the card shows a card already: the card itself, that the user opens, or the cards beside a new one.
    // A list in the body of a new card comes with that card.
    internal static bool IsInAShownList(Card card)
    {
        if (card.FindAncestorOfType<ListCard>() is not { } list)
            return false;

        if (list.ShowsACard)
            return true;

        return list.FindAncestorOfType<Card>() is { IsLoaded: false } outer && IsInAShownList(outer);
    }

    // The bodies of the new cards come in turn (ContentControlInTurn). The list keeps its height until they are in, so the panel around it keeps its scroll place.
    // ApplicationIdle is below the priority of the bodies.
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

    private IEnumerable<Card> Cards() =>
        items.GetRealizedContainers().OfType<ContentPresenter>().Select(container => container.Child).OfType<Card>();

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

        if (Cards().FirstOrDefault(card => card.IsSelected)?.HeaderToggle is { IsFocused: false } header)
            header.Focus(NavigationMethod.Tab);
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
