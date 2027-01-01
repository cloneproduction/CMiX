// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace CMiX.UI.Controls.Collection;

// The place of a card. It makes the card that the ContentTemplate gives only when the place is near the view.
// Until then the place has the height that BodyHeights gives, and what the user sees does not move when the card comes (BodyScrollPlace).
// A card that is not near the view and not in use leaves the window and its bindings go on, until too many cards are out or another place takes it (CardsOut).
public class ContentControlInTurn : ContentControl
{
    private readonly BodyStay stay;
    private BodyHeights heights = new();
    private CardsOut cardsOut = new();
    private Control? body;
    private IDisposable? dataOfBody;
    // The height that the card had last, or 0 when the content has no view. Null: the place follows the heights of the other cards.
    private double? ownHeight;
    private bool hasNoView;
    private bool isInAShownList;
    private bool showIsPosted;
    private bool leaveIsPosted;

    static ContentControlInTurn() => TemplateProperty.OverrideDefaultValue<ContentControlInTurn>(null);

    public ContentControlInTurn()
    {
        EffectiveViewportChanged += OnEffectiveViewportChanged;
        stay = new BodyStay(this, PostLeave);
    }

    public static readonly StyledProperty<bool> IsOpenProperty = AvaloniaProperty.Register<ContentControlInTurn, bool>(nameof(IsOpen), true);

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    // Raised one time for each card that is made.
    public event EventHandler<Card>? CardShown;

    public Card? Card => body as Card;

    internal Control? Body => body;

    protected override Type StyleKeyOverride => typeof(ContentControl);

    internal bool IsBodyInTheWindow => body is not null && VisualChildren.Contains(body);

    private bool IsBodyKept => body is not null && !VisualChildren.Contains(body);

    // True until the first frame of an item that the user adds or moves.
    private bool IsNew => isInAShownList && !IsLoaded;

    private bool IsOfTheSelectedItem => ReferenceEquals(this.FindAncestorOfType<ListCard>()?.SelectedItem, Content);

    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);
        cardsOut = CardsOut.Around(this);
        cardsOut.Watch(this);
        if (IsBodyKept)
            cardsOut.AddInAttach(this);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        heights = BodyHeights.Around(this);
        heights.Changed += OnHeightsChanged;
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
        ownHeight = null;
        hasNoView = false;
        if (!IsBodyInTheWindow)
            BodyScrollPlace.KeepInThisLayout(this);
        InvalidateMeasure();
    }

    // A card in the window never follows the others: two cards of one type with two heights would measure each other for ever.
    private void OnHeightsChanged()
    {
        if (IsBodyInTheWindow || ownHeight is not null || Content is null)
            return;

        BodyScrollPlace.KeepInThisLayout(this);
        InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Content is null)
            return default;

        if (!IsBodyInTheWindow)
            return new Size(0, ownHeight ?? heights.HeightFor(this));

        var size = LayoutHelper.MeasureChild(body, availableSize, Padding);
        ownHeight = size.Height;
        heights.Keep(this, size.Height);
        return size;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (IsBodyInTheWindow)
            LayoutHelper.ArrangeChild(body, finalSize, Padding);
        return finalSize;
    }

    // Runs inside the layout pass, so a kept card and the card of a new item are in the same frame as the change that shows them.
    private void OnEffectiveViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
    {
        stay.Viewport = e.EffectiveViewport;
        if (stay.IsNearTheView && (IsBodyKept || IsNew) || IsNew && IsOfTheSelectedItem)
            Show();
        PostShow();
        PostLeave();
    }

    private bool CanShow => !IsBodyInTheWindow && !hasNoView && Content is not null && stay.IsNearTheView;

    // Each card has a job of its own, so the keys and the mouse work between two cards.
    private void PostShow()
    {
        if (showIsPosted || !CanShow)
            return;

        showIsPosted = true;
        Dispatcher.UIThread.Post(ShowWhenNear, DispatcherPriority.Background);
    }

    // The first layout applies a change that waits, so the scroll follows only the change of this card.
    private void ShowWhenNear()
    {
        showIsPosted = false;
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
        if (IsBodyInTheWindow || hasNoView || Content is null)
            return;

        BodyScrollPlace.KeepInThisLayout(this);
        MeasureAgain();
        cardsOut.Remove(this);
        if (body is null)
            cardsOut.GiverFor(this)?.GiveCardTo(this);
        if (body is not null)
        {
            VisualChildren.Add(body);
            return;
        }

        body = MakeBody();
        if (body is null)
        {
            ownHeight = 0;
            hasNoView = true;
            return;
        }

        // ContentControl adds content that is a control to the logical children.
        ItemsControlCards.Of(this)?.AddCard(body);
        if (body.Parent is null)
            LogicalChildren.Add(body);
        VisualChildren.Add(body);
        if (Card is not null)
            CardShown?.Invoke(this, Card);
    }

    private bool CanLeave => IsBodyInTheWindow && stay.IsFarFromTheView && !stay.IsInUse();

    // The job comes after the frame, so a card that comes at once gives its height first.
    private void PostLeave()
    {
        if (leaveIsPosted || !IsBodyInTheWindow || !stay.IsFarFromTheView)
            return;

        leaveIsPosted = true;
        Dispatcher.UIThread.Post(LeaveWhenFar, DispatcherPriority.Background);
    }

    private void LeaveWhenFar()
    {
        leaveIsPosted = false;
        if (!CanLeave)
            return;

        // The height and the view of now. The layout does not measure a place in a closed card.
        UpdateLayout();
        if (!CanLeave || !IsMeasureValid && IsEffectivelyVisible)
            return;

        VisualChildren.Remove(body!);
        MeasureAgain();
        cardsOut.Add(this);
    }

    private void MeasureAgain()
    {
        InvalidateMeasure();
        (this.GetVisualParent() as Layoutable)?.InvalidateMeasure();
    }

    private Control? MakeBody()
    {
        if (Content is null || Content is Control && ContentTemplate is null)
            return Content as Control;

        var made = this.FindDataTemplate(Content, ContentTemplate)?.Build(Content);
        // The priority of a style: a DataContext that the view sets itself wins.
        dataOfBody = made?.SetValue(DataContextProperty, Content, BindingPriority.Style);
        return made;
    }

    // The new item comes before the old one goes, so the card always has an item and never sees the item of the list.
    private void GiveCardTo(ContentControlInTurn place)
    {
        cardsOut.Remove(this);
        place.body = body;
        place.dataOfBody = body!.SetValue(DataContextProperty, place.Content, BindingPriority.Style);
        dataOfBody?.Dispose();
        place.Card?.IsSelected = place.IsOfTheSelectedItem;
        (body, dataOfBody) = (null, null);
    }

    // The place keeps the last height of the card.
    internal void DropCard()
    {
        if (body is null)
            return;

        cardsOut.Remove(this);
        VisualChildren.Remove(body);
        LogicalChildren.Remove(body);
        (body.Parent as ItemsControlCards)?.RemoveCard(body);
        dataOfBody?.Dispose();
        dataOfBody = null;
        body = null;
    }
}
