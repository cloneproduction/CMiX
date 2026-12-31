// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The bodies of the open cards of the filters, the modulators and the modifiers. A body that is not near the view is not in the window.
internal static class CardBodies
{
    // A rule that reads the bodies calls this, else it passes with fewer bodies.
    public static void AssertEveryOneIsInTheWindow(Visual root)
    {
        var open = OpenIn(root);
        Assert.Equal(open.Count, open.Count(control => control.GetVisualChildren().Any()));
    }

    // Also the cards in a body that is out of the window: it is a logical child.
    public static List<Card> CardsIn(Visual root) => PartsIn(root).OfType<Card>().ToList();

    private static IEnumerable<Visual> PartsIn(Visual root) => ChildrenOf(root).SelectMany(PartsIn).Prepend(root);

    private static IEnumerable<Visual> ChildrenOf(Visual part) =>
        part is ContentControlInTurn control ? control.GetLogicalChildren().OfType<Visual>() : part.GetVisualChildren();

    private static List<ContentControlInTurn> OpenIn(Visual root) =>
        root.GetVisualDescendants().OfType<Card>()
            .Where(card => card is { IsExpanded: true, IsEffectivelyVisible: true })
            .Select(card => card.Content).OfType<ContentControlInTurn>().ToList();
}
