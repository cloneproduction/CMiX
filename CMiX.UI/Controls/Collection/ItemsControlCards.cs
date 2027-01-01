// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;

namespace CMiX.UI.Controls.Collection;

// The items of ListCard. The cards are its logical children, so a card that goes from one place to another does not move in the logical tree.
internal sealed class ItemsControlCards : ItemsControl
{
    protected override Type StyleKeyOverride => typeof(ItemsControl);

    // Null when the place is not the root of an item of such a list.
    public static ItemsControlCards? Of(ContentControlNearView place) => (place.Parent as ContentPresenter)?.Parent as ItemsControlCards;

    // A control that is the content of its place has a parent already and stays there.
    public void AddCard(Control card)
    {
        if (card.Parent is null)
            LogicalChildren.Add(card);
    }

    public void RemoveCard(Control card) => LogicalChildren.Remove(card);
}
