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

// Shows its content one job after it enters the window, so a list of cards shows its headers first.
// In a card that the user opens, adds or moves, the content shows at once: only the bodies of a new list wait.
// The control has no template: it makes the body of its content itself and keeps it. Content with no view has no body.
public class ContentControlInTurn : ContentControl
{
    static ContentControlInTurn()
    {
        TemplateProperty.OverrideDefaultValue<ContentControlInTurn>(null);
    }

    private Control? body;
    private IDisposable? dataOfBody;
    private bool waits;
    private bool wasShown;

    protected override Type StyleKeyOverride => typeof(ContentControl);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (wasShown || this.FindAncestorOfType<Card>() is { } card && IsInAShownList(card))
        {
            ShowBody();
            return;
        }

        waits = true;
        Dispatcher.UIThread.Post(ShowInTurn, DispatcherPriority.Background);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        waits = false;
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
        if (change.Property != ContentProperty && change.Property != ContentTemplateProperty)
            return;

        DropBody();
        if (wasShown && this.IsAttachedToVisualTree())
            ShowBody();
    }

    protected override Size MeasureOverride(Size availableSize) => LayoutHelper.MeasureChild(body, availableSize, Padding);

    protected override Size ArrangeOverride(Size finalSize)
    {
        LayoutHelper.ArrangeChild(body, finalSize, Padding);
        return finalSize;
    }

    private void ShowInTurn()
    {
        if (!waits)
            return;

        waits = false;
        ShowBody();
    }

    private void ShowBody()
    {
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
        InvalidateMeasure();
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
        InvalidateMeasure();
    }
}
