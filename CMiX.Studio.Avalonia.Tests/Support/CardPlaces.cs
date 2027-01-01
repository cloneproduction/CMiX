// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;
using CMiX.UI.Controls.Collection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The cards of the filters, the modulators and the modifiers, and their places. A card that is not near the view is not in the window.
internal static class CardPlaces
{
    // A rule that reads the open cards calls this, else it passes with fewer cards. The count comes from the model, not from the view.
    public static void AssertEveryOneIsInTheWindow(Visual root, int count)
    {
        var open = OpenIn(root);
        Assert.Equal(count, open.Count);
        Assert.Equal(count, open.Count(place => CardInTheWindow(place) is Card { IsExpanded: true }));
    }

    // The cards that the inspector shows for an item, with the cards inside them. The items in its texture slots do not count.
    public static int CountFor(object? item) => ListsOf(item).SelectMany(list => list.ManagerData.Items).Sum(card => 1 + CountFor(card));

    private static IEnumerable<PrefabManager> ListsOf(object? item)
    {
        if (item is ITextureModifiable filtered)
            yield return filtered.TextureModifierManager;
        if (item is IModifiable modified)
            yield return modified.ModifierManager;
        if (item is IModulatable modulated)
            yield return modulated.ModulatorManager;
    }

    // The card is a logical child of its list, also when it is out of the window. Null when no place has the card.
    public static ContentControlNearView? PlaceOf(Card card) =>
        (card.Parent as ItemsControl)?.GetRealizedContainers().SelectMany(container => container.GetVisualChildren())
            .OfType<ContentControlNearView>().SingleOrDefault(place => place.Card == card);

    // The card of the place, also when it is out of the window.
    public static Control? CardMadeIn(ContentControlNearView place) => place.Card;

    // Also the cards far from the view. Those leave the window again. A card inside a card gets its place first when the outer card is made.
    public static void MakeEveryOne(Visual root)
    {
        while (PlacesIn(root).Where(place => place.Card is null).ToList() is { Count: > 0 } waiting)
            foreach (var place in waiting)
                Assert.NotNull(place.ShowNow());
        TestServiceProviderFactory.Pump();
    }

    public static Control? CardInTheWindow(ContentControlNearView place) => place.GetVisualChildren().OfType<Control>().SingleOrDefault();

    // The places that are near the view now, by the distance of CardStay: a tenth of the window height.
    public static List<ContentControlNearView> PlacesNearTheView(Window window, ScrollViewer scroller)
    {
        var near = window.Bounds.Height * 0.1;
        return PlacesIn(scroller).Where(IsNear).ToList();

        bool IsNear(ContentControlNearView place) =>
            place.TranslatePoint(default, scroller) is { } top && top.Y + place.Bounds.Height >= -near && top.Y <= scroller.Viewport.Height + near;
    }

    // Also the cards that are out of the window.
    public static List<Card> CardsIn(Visual root) => PartsIn(root).OfType<Card>().ToList();

    // Also the places that wait for their card.
    public static List<ContentControlNearView> PlacesIn(Visual root) => PartsIn(root).OfType<ContentControlNearView>().ToList();

    private static IEnumerable<Visual> PartsIn(Visual root) => ChildrenOf(root).SelectMany(PartsIn).Prepend(root);

    private static IEnumerable<Visual> ChildrenOf(Visual part) =>
        part is ContentControlNearView { Card: { } card } ? [card] : part.GetVisualChildren();

    private static List<ContentControlNearView> OpenIn(Visual root) =>
        root.GetVisualDescendants().OfType<ContentControlNearView>().Where(place => place is { IsOpen: true, IsEffectivelyVisible: true }).ToList();
}
