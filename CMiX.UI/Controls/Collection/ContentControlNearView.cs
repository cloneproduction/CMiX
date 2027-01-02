// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace CMiX.UI.Controls.Collection;

// The place of a card. It makes the card that the ContentTemplate gives only when the place is near the view.
// Until then the place has the height that CardHeights gives, and what the user sees does not move when the card comes (CardScrollPlace).
// A card that is not near the view and not in use leaves the window and its bindings go on, until too many cards are out or another place takes it (CardsOut).
public class ContentControlNearView : ContentControl
{
    private readonly CardStay stay;
    private readonly CardJob show;
    private readonly CardJob leave;
    private CardHeights heights = new();
    private CardsOut cardsOut = new();
    private Control? card;
    private IDisposable? dataOfCard;
    // The height that the card had last, or 0 when the content has no view. Null: the place follows the heights of the other cards.
    private double? ownHeight;
    private bool hasNoView;
    private bool isInAShownList;

    static ContentControlNearView() => TemplateProperty.OverrideDefaultValue<ContentControlNearView>(null);

    public ContentControlNearView()
    {
        EffectiveViewportChanged += OnEffectiveViewportChanged;
        ResourcesChanged += (_, _) => InvalidateVisual();
        stay = new CardStay(this, PostLeave, PostShow);
        show = new CardJob(ShowWhenNear);
        leave = new CardJob(LeaveWhenFar);
    }

    public static readonly StyledProperty<bool> IsOpenProperty = AvaloniaProperty.Register<ContentControlNearView, bool>(nameof(IsOpen), true);

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    // Raised one time for each card that is made.
    public event EventHandler<Card>? CardShown;

    public Card? Card => card as Card;

    internal Control? CardControl => card;

    protected override Type StyleKeyOverride => typeof(ContentControl);

    internal bool IsCardInTheWindow => card is not null && VisualChildren.Contains(card);

    private bool IsCardKept => card is not null && !VisualChildren.Contains(card);

    // True until the first frame of an item that the user adds or moves.
    private bool IsNew => isInAShownList && !IsLoaded;

    private bool IsOfTheSelectedItem => ReferenceEquals(this.FindAncestorOfType<ListCard>()?.SelectedItem, Content);

    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);
        cardsOut = CardsOut.Around(this);
        cardsOut.Watch(this);
        if (IsCardKept)
            cardsOut.AddInAttach(this);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        heights = CardHeights.Around(this);
        heights.Changed += OnHeightsChanged;
        stay.Start();
        isInAShownList = ListCard.IsInAShownList(this);
        base.OnAttachedToVisualTree(e);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        heights.Changed -= OnHeightsChanged;
        stay.Stop();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BoundsProperty)
        {
            PostShow();
            PostLeave();
        }

        if (change.Property == IsOpenProperty)
            ForgetOwnHeight();

        if (change.Property == ContentProperty || change.Property == ContentTemplateProperty)
        {
            DropCard();
            ForgetOwnHeight();
            PostShow();
        }
    }

    private void ForgetOwnHeight()
    {
        (ownHeight, hasNoView) = (null, false);
        if (!IsCardInTheWindow)
            CardScrollPlace.KeepInThisLayout(this);
        InvalidateMeasure();
    }

    // A card in the window never follows the others: two cards of one type with two heights would measure each other for ever.
    private void OnHeightsChanged()
    {
        if (IsCardInTheWindow || ownHeight is not null || Content is null)
            return;

        CardScrollPlace.KeepInThisLayout(this);
        InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Content is null)
            return default;

        if (!IsCardInTheWindow)
            return new Size(0, ownHeight ?? heights.HeightFor(this));

        var size = LayoutHelper.MeasureChild(card, availableSize, Padding);
        ownHeight = size.Height;
        heights.Keep(this, size.Height);
        return size;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (IsCardInTheWindow)
            LayoutHelper.ArrangeChild(card, finalSize, Padding);
        return finalSize;
    }

    public override void Render(DrawingContext context)
    {
        if (!IsCardInTheWindow)
            CardTitle.Draw(this, context);
    }

    // Runs inside the layout pass, so a kept card and the card of a new item are in the same frame as the change that shows them.
    private void OnEffectiveViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
    {
        stay.Viewport = e.EffectiveViewport;
        if (stay.IsNearTheView && (IsCardKept || IsNew) || IsNew && IsOfTheSelectedItem)
            Show();
        PostShow();
        PostLeave();
    }

    private bool CanShow => !IsCardInTheWindow && !hasNoView && Content is not null && stay.IsNearTheView && (card is not null || !stay.IsBarFast);

    // Each card has a job of its own, so the keys and the mouse work between two cards.
    private void PostShow()
    {
        if (CanShow)
            show.Post();
    }

    // The first layout applies a change that waits, so the scroll follows only the change of this card.
    private void ShowWhenNear()
    {
        if (!CanShow)
            return;

        UpdateLayout();
        if (!CanShow)
            return;

        Show();
        UpdateLayout();
    }

    // Brings the card into the window and lays it out, so its header can take the focus. Null when the content has no card.
    public Control? ShowNow()
    {
        Show();
        UpdateLayout();
        PostLeave();
        return Card?.HeaderToggle;
    }

    private void Show()
    {
        if (IsCardInTheWindow || hasNoView || Content is null)
            return;

        CardScrollPlace.KeepInThisLayout(this);
        MeasureAgain();
        cardsOut.Remove(this);
        if (card is null)
            cardsOut.GiverFor(this)?.GiveCardTo(this);
        if (card is not null)
        {
            VisualChildren.Add(card);
            return;
        }

        card = MakeCard();
        if (card is null)
        {
            (ownHeight, hasNoView) = (0, true);
            return;
        }

        // ContentControl adds content that is a control to the logical children.
        ItemsControlCards.Of(this)?.AddCard(card);
        if (card.Parent is null)
            LogicalChildren.Add(card);
        VisualChildren.Add(card);
        if (Card is not null)
            CardShown?.Invoke(this, Card);
    }

    private bool CanLeave => IsCardInTheWindow && stay.IsFarFromTheView && !stay.IsInUse();

    // The job comes after the frame, so a card that comes at once gives its height first.
    private void PostLeave()
    {
        if (IsCardInTheWindow && stay.IsFarFromTheView)
            leave.Post();
    }

    private void LeaveWhenFar()
    {
        if (!CanLeave)
            return;

        // The height and the view of now. The layout does not measure a place in a closed card.
        UpdateLayout();
        if (!CanLeave || !IsMeasureValid && IsEffectivelyVisible)
            return;

        VisualChildren.Remove(card!);
        MeasureAgain();
        cardsOut.Add(this);
    }

    private void MeasureAgain()
    {
        InvalidateMeasure();
        (this.GetVisualParent() as Layoutable)?.InvalidateMeasure();
    }

    private Control? MakeCard()
    {
        if (Content is null || Content is Control && ContentTemplate is null)
            return Content as Control;

        var made = this.FindDataTemplate(Content, ContentTemplate)?.Build(Content);
        // The priority of a style: a DataContext that the view sets itself wins.
        dataOfCard = made?.SetValue(DataContextProperty, Content, BindingPriority.Style);
        return made;
    }

    // The new item comes before the old one goes, so the card always has an item and never sees the item of the list.
    private void GiveCardTo(ContentControlNearView place)
    {
        cardsOut.Remove(this);
        place.card = card;
        place.dataOfCard = card!.SetValue(DataContextProperty, place.Content, BindingPriority.Style);
        dataOfCard?.Dispose();
        place.Card?.IsSelected = place.IsOfTheSelectedItem;
        (card, dataOfCard) = (null, null);
    }

    // The place keeps the last height of the card.
    internal void DropCard()
    {
        if (card is null)
            return;

        cardsOut.Remove(this);
        VisualChildren.Remove(card);
        LogicalChildren.Remove(card);
        (card.Parent as ItemsControlCards)?.RemoveCard(card);
        dataOfCard?.Dispose();
        (card, dataOfCard) = (null, null);
    }
}
