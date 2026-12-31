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
using CMiX.UI.Panels;

namespace CMiX.UI.Controls.Collection;

// Shows its content in a job of its own, so a list of cards shows its headers first: near the view after the first layout, else in an idle moment.
// Until then it has the height that BodyHeights gives. BodyHeights keeps the height of a body only when every body inside it is in.
// What the user sees keeps its place while a body comes in its turn (BodyScrollPlace).
// In a card that the user opens, adds or moves, the content shows at once: only the bodies of a new list wait.
// The control has no template: it makes the body of its content itself and keeps it. Content with no view has no body.
public class ContentControlInTurn : ContentControl
{
    // The part of the window height above and below the view that is near the view.
    private const double NearTheView = 0.1;

    static ContentControlInTurn()
    {
        TemplateProperty.OverrideDefaultValue<ContentControlInTurn>(null);
    }

    public ContentControlInTurn()
    {
        EffectiveViewportChanged += OnEffectiveViewportChanged;
    }

    private Control? body;
    private IDisposable? dataOfBody;
    private BodyHeights heights = new();
    private Rect viewport;
    // Not null while the body waits. A job of an older turn does nothing.
    private object? turn;
    private bool wasShown;
    // The control around this one, while it counts this one as waiting.
    private ContentControlInTurn? outer;
    // The number of controls directly inside the body that wait, or that have a control that waits inside.
    private int waitingInside;

    protected override Type StyleKeyOverride => typeof(ContentControl);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        heights = BodyHeights.Around(this);
        base.OnAttachedToVisualTree(e);
        if (wasShown || this.FindAncestorOfType<Card>() is { } card && IsInAShownList(card))
        {
            ShowBody();
            return;
        }

        WaitForTurn();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        EndTurn();
        base.OnDetachedFromVisualTree(e);
    }

    // True when the list shows a card already: the card itself, that the user opens, or the cards beside a new one.
    // A list in the body of a new card comes with that card.
    private static bool IsInAShownList(Card card)
    {
        if (card.FindAncestorOfType<ListCard>() is not { } list)
            return false;

        if (list.ShowsACard)
            return true;

        return list.FindAncestorOfType<Card>() is { IsLoaded: false } outer && IsInAShownList(outer);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BoundsProperty)
            ComeSoonerNearTheView();

        if (change.Property != ContentProperty && change.Property != ContentTemplateProperty)
            return;

        DropBody();
        InvalidateMeasure();
        if (!this.IsAttachedToVisualTree())
            return;

        if (Content is null)
            EndTurn();
        else if (wasShown)
            ShowBody();
        else
            WaitForTurn();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (turn is not null)
            return new Size(0, heights.HeightFor(Content!));

        var size = LayoutHelper.MeasureChild(body, availableSize, Padding);
        if (body is not null && waitingInside == 0)
            heights.Keep(Content!, size.Height - SpaceOfLastSection());
        return size;
    }

    // The space that the body of the card does not give below the last section. A place has no section, so its height is smaller by this space.
    private double SpaceOfLastSection()
    {
        if (this.GetVisualParent() is PanelSectionBody around && StackPanelSections.LastPartOf(this) is ExpanderIndented last)
            return around.SpaceOf(last);

        return 0;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        LayoutHelper.ArrangeChild(body, finalSize, Padding);
        return finalSize;
    }

    private bool IsNearTheView
    {
        get
        {
            if (viewport.Height <= 0 || TopLevel.GetTopLevel(this) is not { } window)
                return false;

            var margin = new Thickness(0, NearTheView * window.Bounds.Height);
            return viewport.Inflate(margin).Intersects(new Rect(Bounds.Size));
        }
    }

    private void OnEffectiveViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
    {
        viewport = e.EffectiveViewport;
        ComeSoonerNearTheView();
    }

    // A place comes near the view by a scroll, or because it grows.
    private void ComeSoonerNearTheView()
    {
        if (turn is not null && IsNearTheView)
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
        if (outer is not null)
            return;

        outer = this.FindAncestorOfType<ContentControlInTurn>();
        if (outer is null)
            return;

        outer.waitingInside++;
        outer.EnterOuter();
    }

    private void LeaveOuter()
    {
        if (outer is null || turn is not null || waitingInside > 0)
            return;

        var left = outer;
        outer = null;
        left.waitingInside--;
        if (left.waitingInside > 0)
            return;

        MeasureAgainUpTo(left);
        left.LeaveOuter();
    }

    // The parts between are measured again too, so the outer control never keeps a height with an old place in it.
    private void MeasureAgainUpTo(ContentControlInTurn around)
    {
        for (var part = this.GetVisualParent(); part is not null && part != around; part = part.GetVisualParent())
            (part as Layoutable)?.InvalidateMeasure();
        around.InvalidateMeasure();
    }

    private void ShowWhenNear(object? turnOfJob)
    {
        if (turnOfJob == turn && IsNearTheView)
            ShowBodyInTurn();
    }

    private void ShowWhenIdle(object? turnOfJob)
    {
        if (turnOfJob == turn)
            ShowBodyInTurn();
    }

    // The first layout applies a change that waits, so the scroll follows only the change of this body.
    private void ShowBodyInTurn()
    {
        var turnOfJob = turn;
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
    }

    private Control? MakeBody()
    {
        if (Content is null)
            return null;

        if (Content is Control control && ContentTemplate is null)
            return control;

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
