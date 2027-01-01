// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace CMiX.UI.Controls.Collection;

// The place of a card. The body is the card that the ContentTemplate makes: at once for an item that the user adds or moves, else in a job of its own.
// Until then the place has the height that BodyHeights gives, and what the user sees does not move when the card comes (BodyScrollPlace).
// A card that is not near the view and not in use leaves the window and stays a logical child, so its bindings go on.
public class ContentControlInTurn : ContentControl
{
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

    private readonly BodyStay stay;

    private Control? body;
    private IDisposable? dataOfBody;
    private BodyHeights heights = new();
    // Not null while the body waits. A job of an older turn does nothing.
    private object? turn;
    private bool wasShown;
    // The height of the place of a body that is out of the window. Null when the state changed after the body left.
    private double? keptHeight;
    private bool leaveIsPosted;
    // The control around this one, while it counts this one as waiting.
    private ContentControlInTurn? outer;
    // The number of controls directly inside the body that wait, or that have a control that waits inside.
    private int waitingInside;

    protected override Type StyleKeyOverride => typeof(ContentControl);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        heights = BodyHeights.Around(this);
        base.OnAttachedToVisualTree(e);
        if (IsBodyKept)
            return;

        if (wasShown || ListCard.IsInAShownList(this))
            ShowBody();
        else
            WaitForTurn();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        EndTurn();
        stay.Stop();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BoundsProperty)
        {
            ComeSoonerNearTheView();
            PostLeave();
        }

        if (change.Property == IsOpenProperty)
        {
            if (IsBodyKept)
                BodyScrollPlace.KeepInThisLayout(this);
            keptHeight = null;
            InvalidateMeasure();
        }

        if (change.Property != ContentProperty && change.Property != ContentTemplateProperty)
            return;

        DropBody();
        InvalidateMeasure();
        if (Content is null || !this.IsAttachedToVisualTree())
            EndTurn();
        else if (wasShown)
            ShowBody();
        else
            WaitForTurn();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (turn is not null || IsBodyKept)
            return new Size(0, keptHeight ?? heights.HeightFor(this));

        var size = LayoutHelper.MeasureChild(body, availableSize, Padding);
        if (body is not null && waitingInside == 0)
            heights.Keep(this, BodyHeights.OfPlaceOf(this, size.Height));
        return size;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        LayoutHelper.ArrangeChild(body, finalSize, Padding);
        return finalSize;
    }

    private bool IsBodyInTheWindow => body is not null && VisualChildren.Contains(body);

    private bool IsBodyKept => body is not null && !VisualChildren.Contains(body);

    // Runs inside the layout pass, so a kept body is back in the same frame as the scroll that shows it.
    private void OnEffectiveViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
    {
        stay.Viewport = e.EffectiveViewport;
        ComeSoonerNearTheView();
        if (IsBodyKept && stay.IsNearTheView)
            ReturnBody();
        PostLeave();
    }

    // A place comes near the view by a scroll, or because it grows.
    private void ComeSoonerNearTheView()
    {
        if (turn is not null && stay.IsNearTheView)
            Dispatcher.UIThread.Post(ShowWhenNear, turn, DispatcherPriority.Background);
    }

    private void WaitForTurn()
    {
        if (turn is not null || Content is null)
            return;

        turn = new object();
        heights.Changed += InvalidateMeasure;
        EnterOuter();
        Dispatcher.UIThread.Post(ShowWhenIdle, turn, DispatcherPriority.ContextIdle);
    }

    private void EndTurn()
    {
        turn = null;
        heights.Changed -= InvalidateMeasure;
        LeaveOuter();
    }

    private void EnterOuter()
    {
        if (outer is not null || this.FindAncestorOfType<ContentControlInTurn>() is not { } around)
            return;

        outer = around;
        around.waitingInside++;
        around.EnterOuter();
    }

    private void LeaveOuter()
    {
        if (outer is null || turn is not null || waitingInside > 0)
            return;

        var left = outer;
        outer = null;
        if (--left.waitingInside > 0)
            return;

        left.PostLeave();
        BodyHeights.MeasureAgain(this, left);
        left.LeaveOuter();
    }

    private void ShowWhenNear(object? turnOfJob)
    {
        if (stay.IsNearTheView)
            ShowWhenIdle(turnOfJob);
    }

    // The first layout applies a change that waits, so the scroll follows only the change of this body.
    private void ShowWhenIdle(object? turnOfJob)
    {
        if (turnOfJob != turn)
            return;

        UpdateLayout();
        if (turnOfJob != turn)
            return;

        var place = BodyScrollPlace.Around(this);
        ShowBody();
        UpdateLayout();
        place?.Restore();
    }

    private void ShowBody()
    {
        EndTurn();
        InvalidateMeasure();
        wasShown = true;
        if (body is not null)
            return;

        body = MakeBody();
        if (body is null)
            return;

        // ContentControl adds content that is a control to the logical children.
        if (!LogicalChildren.Contains(body))
            LogicalChildren.Add(body);
        VisualChildren.Add(body);
        if (Card is not null)
            CardShown?.Invoke(this, Card);
        PostLeave();
    }

    // Brings the card into the window and lays it out, so its header can take the focus. Null when the content has no card.
    public Control? ShowNow()
    {
        ShowBody();
        if (IsBodyKept)
            ReturnBody();
        UpdateLayout();
        return Card?.HeaderToggle;
    }

    private void ReturnBody()
    {
        BodyScrollPlace.KeepInThisLayout(this);
        VisualChildren.Add(body!);
        BodyHeights.MeasureAgain(this, (Layoutable)this.GetVisualParent()!);
    }

    // The job comes after the frame, so a body that comes at once gives its height first.
    private void PostLeave()
    {
        if (leaveIsPosted || !IsBodyInTheWindow || !stay.IsFarFromTheView)
            return;

        leaveIsPosted = true;
        Dispatcher.UIThread.Post(LeaveWhenFar, DispatcherPriority.Background);
    }

    private bool CanLeave => IsBodyInTheWindow && waitingInside == 0 && stay.IsFarFromTheView && !stay.IsInUse();

    private void LeaveWhenFar()
    {
        leaveIsPosted = false;
        if (!CanLeave)
            return;

        // The height and the view of now.
        UpdateLayout();
        if (!CanLeave || !IsMeasureValid)
            return;

        keptHeight = BodyHeights.OfPlaceOf(this, DesiredSize.Height);
        VisualChildren.Remove(body!);
        BodyHeights.MeasureAgain(this, (Layoutable)this.GetVisualParent()!);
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

    private void DropBody()
    {
        if (body is null)
            return;

        VisualChildren.Remove(body);
        LogicalChildren.Remove(body);
        dataOfBody?.Dispose();
        dataOfBody = null;
        body = null;
    }
}
