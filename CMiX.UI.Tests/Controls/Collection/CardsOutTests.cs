// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Collection;

// At most 24 cards stay out of the window for one ScrollViewer, with the cards inside them. The one that is out for the longest time goes.
public class CardsOutTests
{
    private const int MostCards = 24;
    private const double CardHeight = 600;

    private static Control? CardMadeIn(ContentControlNearView place) => place.GetLogicalChildren().OfType<Control>().SingleOrDefault();

    private static bool IsOut(ContentControlNearView place) => CardMadeIn(place) is not null && !place.GetVisualChildren().Any();

    // The card has places inside, one below the other.
    private static ContentControlNearView NewPlace(int inside = 0) => new()
    {
        Content = "text",
        ContentTemplate = new FuncDataTemplate<string>((_, _) =>
        {
            var stack = new StackPanel { MinHeight = CardHeight };
            stack.Children.AddRange(NewPlaces(inside));
            return stack;
        })
    };

    private static List<ContentControlNearView> PlacesInside(ContentControlNearView place) => ((StackPanel)CardMadeIn(place)!).Children.Cast<ContentControlNearView>().ToList();

    private static List<ContentControlNearView> NewPlaces(int count) => Enumerable.Range(0, count).Select(_ => NewPlace()).ToList();

    private static ScrollViewer ScrollerWith(IEnumerable<ContentControlNearView> places)
    {
        var stack = new StackPanel();
        stack.Children.AddRange(places);
        return new ScrollViewer { Content = stack };
    }

    private static Window Show(Control content) => TestWindow.Show(content, 400, 300);

    // Brings the card of the place into view. The card that was in view leaves the window.
    private static void ScrollTo(ScrollViewer scroller, ContentControlNearView place)
    {
        scroller.Offset = new Vector(0, place.TranslatePoint(default, (Visual)scroller.Content!)!.Value.Y + 150);
        Dispatcher.UIThread.RunJobs();
        Assert.Single(place.GetVisualChildren());
    }

    private static void ScrollThrough(ScrollViewer scroller, IEnumerable<ContentControlNearView> places)
    {
        foreach (var place in places)
            ScrollTo(scroller, place);
    }

    private static List<int> Dropped(List<ContentControlNearView> places) =>
        Enumerable.Range(0, places.Count).Where(index => CardMadeIn(places[index]) is null).ToList();

    [AvaloniaFact]
    public void Add_MoreThan24_DropsTheCardsThatAreOutForTheLongestTime()
    {
        var places = NewPlaces(30);
        var scroller = ScrollerWith(places);
        var window = Show(scroller);

        ScrollThrough(scroller, places.Take(MostCards + 1));
        Assert.Equal(Enumerable.Range(MostCards + 1, 5), Dropped(places));
        Assert.Equal(MostCards, places.Count(IsOut));

        ScrollThrough(scroller, places.Skip(MostCards + 1));
        Assert.Equal(Enumerable.Range(0, 5), Dropped(places));

        // The second call works as the first: up again, the lowest cards are out for the longest time.
        ScrollThrough(scroller, places.AsEnumerable().Reverse().Skip(1));
        Assert.Equal(Enumerable.Range(MostCards + 1, 5), Dropped(places));
        Assert.Equal(MostCards, places.Count(IsOut));
        window.Close();
    }

    [AvaloniaFact]
    public void Add_ACardThatCameBack_IsNotTheNextOneThatGoes()
    {
        var places = NewPlaces(30);
        var scroller = ScrollerWith(places);
        var window = Show(scroller);
        ScrollThrough(scroller, places.Take(MostCards));
        var first = CardMadeIn(places[0]);

        ScrollTo(scroller, places[0]);
        Assert.Same(first, CardMadeIn(places[0]));
        ScrollThrough(scroller, places.Skip(MostCards).Take(2));

        Assert.Same(first, CardMadeIn(places[0]));
        Assert.True(IsOut(places[0]));
        Assert.Null(CardMadeIn(places[1]));
        window.Close();
    }

    [AvaloniaFact]
    public void Drop_ACard_KeepsTheHeightOfItsPlaceAndMakesANewCardNearTheView()
    {
        var places = NewPlaces(30);
        var scroller = ScrollerWith(places);
        var window = Show(scroller);
        var old = CardMadeIn(places[0])!;
        old.Height = 700;
        ScrollThrough(scroller, places);

        Assert.Null(CardMadeIn(places[0]));
        Assert.Null(old.Parent);
        Assert.Null(old.DataContext);
        Assert.Equal(700, places[0].Bounds.Height);

        ScrollTo(scroller, places[0]);
        Assert.NotSame(old, CardMadeIn(places[0]));
        Assert.Equal(CardHeight, places[0].Bounds.Height);
        window.Close();
    }

    [AvaloniaFact]
    public void Add_InTwoScrollViewers_KeepsACountForEachOne()
    {
        var (left, right) = (NewPlaces(MostCards + 1), NewPlaces(MostCards + 1));
        var (leftScroller, rightScroller) = (ScrollerWith(left), ScrollerWith(right));
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*") };
        Grid.SetColumn(rightScroller, 1);
        grid.Children.AddRange([leftScroller, rightScroller]);
        var window = Show(grid);

        ScrollThrough(leftScroller, left);
        ScrollThrough(rightScroller, right);

        Assert.Equal(MostCards, left.Count(IsOut));
        Assert.Equal(MostCards, right.Count(IsOut));
        window.Close();
    }

    // A card inside can leave before the card around it. Each card that lives and is not in the window counts one time.
    [AvaloniaFact]
    public void Add_CardsWithCardsInside_CountsEachCardOneTime()
    {
        var places = Enumerable.Range(0, 12).Select(_ => NewPlace(inside: 3)).ToList();
        var scroller = ScrollerWith(places);
        var window = Show(scroller);

        foreach (var order in new[] { places, places.AsEnumerable().Reverse() })
        {
            foreach (var place in order)
            {
                ScrollTo(scroller, place);
                ScrollThrough(scroller, PlacesInside(place));
            }

            var living = scroller.GetLogicalDescendants().OfType<ContentControlNearView>().Count(place => CardMadeIn(place) is not null);
            var inTheWindow = scroller.GetVisualDescendants().OfType<ContentControlNearView>().Count(place => place.GetVisualChildren().Any());
            Assert.InRange(living - inTheWindow, MostCards - 3, MostCards);
        }
        window.Close();
    }

    [AvaloniaFact]
    public void Show_AgainAPanelWithCardsOut_CountsThemAgain()
    {
        var places = NewPlaces(40);
        var scroller = ScrollerWith(places);
        var window = Show(scroller);
        ScrollThrough(scroller, places.Take(MostCards + 1));

        for (var call = 0; call < 2; call++)
        {
            var made = places.Select(CardMadeIn).ToList();
            window.Content = null;
            Dispatcher.UIThread.RunJobs();
            window.Content = scroller;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(made, places.Select(CardMadeIn));
        }

        ScrollThrough(scroller, places.Skip(MostCards + 1));
        Assert.Equal(MostCards, places.Count(IsOut));
        window.Close();
    }

    // The places inside a card that is out are not in the visual tree when the panel comes back.
    [AvaloniaFact]
    public void Show_AgainAPanelWithCardsInsideACardOut_CountsThemAgain()
    {
        List<ContentControlNearView> places = [NewPlace(inside: 10), .. NewPlaces(40)];
        var scroller = ScrollerWith(places);
        var window = Show(scroller);
        var inside = PlacesInside(places[0]);
        ScrollThrough(scroller, inside);
        ScrollTo(scroller, places[1]);
        Assert.True(IsOut(places[0]));
        Assert.Equal(9, inside.Count(IsOut));

        window.Content = null;
        Dispatcher.UIThread.RunJobs();
        window.Content = scroller;
        Dispatcher.UIThread.RunJobs();

        // 11 cards are out. 13 more fit, then the next one takes the place of the first.
        ScrollThrough(scroller, places.Skip(2).Take(13));
        Assert.Equal(11, inside.Append(places[0]).Count(place => CardMadeIn(place) is not null));
        ScrollTo(scroller, places[15]);
        Assert.InRange(inside.Append(places[0]).Count(place => CardMadeIn(place) is not null), 0, 10);
        window.Close();
    }

    // The layout does not measure a place in a closed part.
    [AvaloniaFact]
    public void Close_ThePartAroundACard_TakesTheCardOutAlsoAfterAKeyMadeIt()
    {
        var place = NewPlace();
        var part = new PanelCollapse { Child = place, IsExpanded = true };
        var window = Show(new ScrollViewer { Content = new StackPanel { Children = { part } } });
        part.Transitions = null;
        var card = CardMadeIn(place);
        Assert.NotNull(card);

        for (var call = 0; call < 2; call++)
        {
            part.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();
            Assert.True(IsOut(place));

            place.ShowNow();
            Dispatcher.UIThread.RunJobs();
            Assert.True(IsOut(place));

            part.IsExpanded = true;
            window.UpdateLayout();
            Assert.Same(card, place.GetVisualChildren().Single());
            Assert.Equal(CardHeight, place.Bounds.Height);
        }
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData("the panel")]
    [InlineData("the place")]
    [InlineData("the content")]
    public void Remove_WhileCardsAreOut_GivesNoErrorAndLetsTheCardGo(string what)
    {
        var window = Show(new Border());

        var card = RemoveWhileCardsAreOut(what, window);
        Dispatcher.UIThread.RunJobs();

        TestWindow.AssertCollected(card, "The card is still in memory.");
        window.Close();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference RemoveWhileCardsAreOut(string what, Window window)
    {
        var places = NewPlaces(30);
        var scroller = ScrollerWith(places);
        window.Content = scroller;
        Dispatcher.UIThread.RunJobs();
        ScrollThrough(scroller, places.Take(10));
        Assert.True(IsOut(places[0]));
        var card = new WeakReference(CardMadeIn(places[0]));

        switch (what)
        {
            case "the panel":
                window.Content = null;
                return card;
            case "the place":
                ((StackPanel)scroller.Content!).Children.Remove(places[0]);
                break;
            default:
                places[0].Content = null;
                break;
        }

        Dispatcher.UIThread.RunJobs();
        ScrollThrough(scroller, places.Skip(1));
        return card;
    }

    // The cards of a list of cards are the logical children of its items control.
    private sealed record ShownList(Window Window, ScrollViewer Scroller, ListCard List, ObservableCollection<string> Source)
    {
        public List<ContentControlNearView> Places => List.GetVisualDescendants().OfType<ContentControlNearView>().ToList();

        public ItemsControl Items => List.GetVisualDescendants().OfType<ItemsControl>().First();

        public List<Card> Cards => Items.GetLogicalChildren().OfType<Card>().ToList();
    }

    private static ShownList ShowAList(int count)
    {
        var source = new ObservableCollection<string>(Enumerable.Range(0, count).Select(index => $"item {index}"));
        var list = new ListCard
        {
            ItemsSource = source,
            DataContext = "the list",
            ItemTemplate = new FuncDataTemplate<string>((_, _) => new ContentControlNearView
            {
                [!ContentControl.ContentProperty] = new Binding(),
                ContentTemplate = new FuncDataTemplate<string>((_, _) => new Card
                {
                    [!Card.TitleProperty] = new Binding(),
                    IsExpanded = true,
                    Content = new Border { Height = CardHeight }
                })
            })
        };
        var scroller = new ScrollViewer { Content = list };
        return new ShownList(Show(scroller), scroller, list, source);
    }

    private static void ScrollThrough(ShownList shown)
    {
        foreach (var place in shown.Places)
            ScrollTo(shown.Scroller, place);
    }

    [AvaloniaTheory]
    [InlineData(MostCards, MostCards)]
    [InlineData(MostCards + 1, 4)]
    public void Scroll_ThroughAListOfCards_MakesACardForEachItemOnlyUpTo24Items(int count, int most)
    {
        var shown = ShowAList(count);
        var prepared = new List<Card>();
        shown.List.CardPrepared += (_, card) => prepared.Add(card);
        prepared.AddRange(shown.Cards);

        ScrollThrough(shown);
        ScrollThrough(shown);

        Assert.Equal(prepared.Count, prepared.Distinct().Count());
        Assert.InRange(prepared.Count, Math.Min(count, most) == MostCards ? MostCards : 1, most);
        Assert.Equal(prepared.ToHashSet(), shown.Cards.ToHashSet());
        shown.Window.Close();
    }

    [AvaloniaFact]
    public void Scroll_ToTheSelectedItem_SelectsTheUsedCardAndNoOther()
    {
        var shown = ShowAList(30);
        var selected = shown.Source[20];
        shown.List.SelectedItem = selected;
        Dispatcher.UIThread.RunJobs();

        foreach (var place in shown.Places.Concat(shown.Places.AsEnumerable().Reverse()))
        {
            ScrollTo(shown.Scroller, place);
            Assert.Equal(place.Content, place.Card!.Title);
            Assert.All(shown.Places.Where(part => part.Card is not null), part => Assert.Equal(ReferenceEquals(part.Content, selected), part.Card!.IsSelected));
        }
        Assert.InRange(shown.Cards.Count, 1, 6);
        shown.Window.Close();
    }

    [AvaloniaFact]
    public void Show_AgainAListOfCardsWithCardsOut_KeepsNoCardOfThePlacesThatWent()
    {
        var shown = ShowAList(MostCards);
        ScrollThrough(shown);

        for (var call = 0; call < 2; call++)
        {
            var places = shown.Places;
            var cards = shown.Cards;
            shown.Window.Content = null;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(cards, shown.Cards);

            shown.Window.Content = shown.Scroller;
            Dispatcher.UIThread.RunJobs();
            // Avalonia makes the places of a list again when the list comes back to the logical tree.
            Assert.Empty(places.Intersect(shown.Places));
            Assert.All(places, place => Assert.Null(place.Card));
            Assert.Equal(shown.Places.Select(place => place.Card).OfType<Card>(), shown.Cards);
            Assert.Empty(cards.Intersect(shown.Cards));
            ScrollThrough(shown);
            Assert.Equal(MostCards, shown.Cards.Count);
        }

        // In the longer list the new items take the cards that are out, and no card is made.
        for (var index = MostCards; index < 40; index++)
            shown.Source.Add($"item {index}");
        Dispatcher.UIThread.RunJobs();
        ScrollThrough(shown);
        Assert.Equal(MostCards, shown.Cards.Count);
        Assert.Equal(MostCards - 1, shown.Cards.Count(card => !card.IsAttachedToVisualTree()));
        shown.Window.Close();
    }

    [AvaloniaTheory]
    [InlineData("a card that is out", true)]
    [InlineData("a card that is out", false)]
    [InlineData("the card in the window", true)]
    [InlineData("the card in the window", false)]
    [InlineData("every card", true)]
    [InlineData("every card", false)]
    public void Remove_ItemsOfAListOfCards_LetsTheirCardsGoAtOnce(string what, bool isInTheWindow)
    {
        var shown = ShowAList(10);
        ScrollThrough(shown);
        var cards = shown.Places.Select(place => place.Card!).ToList();
        if (!isInTheWindow)
            shown.Window.Content = null;

        List<int> removed = what switch
        {
            "a card that is out" => [0],
            "the card in the window" => [9],
            _ => [.. Enumerable.Range(0, 10)]
        };
        if (removed.Count == 10)
            shown.Source.Clear();
        else
            shown.Source.RemoveAt(removed[0]);

        Assert.Equal(cards.Where((_, index) => !removed.Contains(index)).ToHashSet(), shown.Cards.ToHashSet());
        Assert.All(removed, index => Assert.Null(cards[index].DataContext));
        shown.Window.Close();
    }
}
