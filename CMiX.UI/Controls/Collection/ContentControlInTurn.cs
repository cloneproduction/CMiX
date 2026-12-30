// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace CMiX.UI.Controls.Collection;

// Shows its content one job after it enters the window, so a list of cards shows its headers first.
// In a card that the user opens, adds or moves, the content shows at once: only the bodies of a new list wait.
public class ContentControlInTurn : ContentControl
{
    private bool waits;
    private bool wasShown;

    protected override Type StyleKeyOverride => typeof(ContentControl);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (wasShown)
            return;

        if (this.FindAncestorOfType<Card>() is { } card && IsInAShownList(card))
        {
            wasShown = true;
            return;
        }

        IsVisible = false;
        waits = true;
        Dispatcher.UIThread.Post(Show, DispatcherPriority.Background);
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

    private void Show()
    {
        if (!waits)
            return;

        waits = false;
        wasShown = true;
        IsVisible = true;
    }
}
