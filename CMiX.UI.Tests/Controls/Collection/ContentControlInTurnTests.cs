// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Collection;

// The bodies of a new list come one after the other, after the headers. The body of a card that the user opens, adds or moves comes with its card.
public class ContentControlInTurnTests
{
    private const double BodyHeight = 50;

    private static ContentControlInTurn NewControl() => new() { Content = "text", ContentTemplate = BodyTemplate() };

    private static FuncDataTemplate<string> BodyTemplate() => new((_, _) => NewBody());

    private static Border NewBody() => new() { Height = BodyHeight };

    // The jobs down to the input: the layout is done, and the frame can draw.
    private static void RunFirstFrame() => Dispatcher.UIThread.RunJobs(DispatcherPriority.Input);

    private static Control? BodyIn(ContentControlInTurn control) => control.GetVisualChildren().OfType<Control>().SingleOrDefault();

    private static bool ShowsContent(ContentControlInTurn control) => control.IsEffectivelyVisible && BodyIn(control) is Border { Bounds.Height: BodyHeight };

    [AvaloniaFact]
    public void Attach_ToAWindow_ShowsNoContentBeforeTheNextJobAndTheContentAfterIt()
    {
        var control = NewControl();
        var window = TestWindow.Show(new Panel());

        window.Content = control;
        RunFirstFrame();
        Assert.Null(BodyIn(control));

        Dispatcher.UIThread.RunJobs();
        Assert.True(ShowsContent(control));
        window.Close();
    }

    [AvaloniaFact]
    public void Attach_TwoControls_ShowsOnePerJob()
    {
        var (first, second) = (NewControl(), NewControl());
        var window = TestWindow.Show(new Panel());
        var shown = new List<(bool First, bool Second)>();
        // An input comes between two bodies.
        first.ContentTemplate = new FuncDataTemplate<string>((_, _) =>
        {
            Dispatcher.UIThread.Post(() => shown.Add((ShowsContent(first), ShowsContent(second))), DispatcherPriority.Input);
            return NewBody();
        });

        window.Content = new StackPanel { Children = { first, second } };
        Dispatcher.UIThread.RunJobs();

        Assert.Equal((true, false), Assert.Single(shown));
        Assert.True(ShowsContent(second));
        window.Close();
    }

    [AvaloniaFact]
    public void Detach_BeforeItsTurn_BuildsNoContent()
    {
        var control = NewControl();
        var window = TestWindow.Show(new Panel());
        window.Content = control;
        RunFirstFrame();

        window.Content = null;
        Dispatcher.UIThread.RunJobs();

        Assert.Null(BodyIn(control));

        window.Content = control;
        Dispatcher.UIThread.RunJobs();
        Assert.True(ShowsContent(control));
        window.Close();
    }

    [AvaloniaFact]
    public void Attach_AgainAfterTheFirstShow_ShowsTheContentAtOnce()
    {
        var control = NewControl();
        var window = TestWindow.Show(control);

        for (var call = 0; call < 2; call++)
        {
            window.Content = null;
            Dispatcher.UIThread.RunJobs();
            window.Content = control;
            RunFirstFrame();

            Assert.True(ShowsContent(control));
        }
        window.Close();
    }

    // The type of the item has no data template.
    private sealed record ItemWithNoView;

    [AvaloniaFact]
    public void Attach_AnItemWithNoView_LeavesItsPlaceEmptyAndTheOtherBodiesGoOn()
    {
        var (first, empty, last) = (NewControl(), new ContentControlInTurn { Content = new ItemWithNoView() }, NewControl());
        var window = TestWindow.Show(new StackPanel { Children = { first, empty, last } });

        Assert.True(ShowsContent(first));
        Assert.Null(BodyIn(empty));
        Assert.Equal(0, empty.Bounds.Height);
        Assert.True(ShowsContent(last));
        window.Close();
    }

    [AvaloniaFact]
    public void Content_AnotherAfterTheBodyIsIn_ShowsOnlyTheNewBodyWithItsData()
    {
        var control = NewControl();
        var window = TestWindow.Show(control);

        foreach (var text in new[] { "second", "third" })
        {
            var old = BodyIn(control)!;
            control.Content = text;
            Dispatcher.UIThread.RunJobs();

            Assert.True(ShowsContent(control));
            Assert.Equal(text, BodyIn(control)!.DataContext);
            Assert.Equal([BodyIn(control)!], control.GetLogicalChildren());
            Assert.NotSame(old, BodyIn(control));
            Assert.Null(old.Parent);
            Assert.Null(old.DataContext);
        }
        window.Close();
    }

    [AvaloniaFact]
    public void Content_NullAfterTheBodyIsIn_LeavesNoBody()
    {
        var control = NewControl();
        var window = TestWindow.Show(control);

        control.Content = null;
        Dispatcher.UIThread.RunJobs();

        Assert.Null(BodyIn(control));
        Assert.Empty(control.GetLogicalChildren());
        window.Close();
    }

    [AvaloniaFact]
    public void Content_AControl_IsItsOwnBodyOneTimeAndKeepsTheDataAround()
    {
        var control = new ContentControlInTurn { Content = NewBody(), DataContext = "around" };
        var window = TestWindow.Show(control);

        for (var call = 0; call < 2; call++)
        {
            Assert.True(ShowsContent(control));
            Assert.Same(control.Content, BodyIn(control));
            Assert.Equal([BodyIn(control)!], control.GetLogicalChildren());
            Assert.Equal("around", BodyIn(control)!.DataContext);

            control.Content = NewBody();
            Dispatcher.UIThread.RunJobs();
        }
        window.Close();
    }

    [AvaloniaFact]
    public void Content_AnotherWhileOutOfTheWindow_ShowsTheNewBodyAtTheNextShow()
    {
        var control = NewControl();
        var window = TestWindow.Show(control);

        window.Content = null;
        control.Content = "second";
        Dispatcher.UIThread.RunJobs();
        Assert.Null(BodyIn(control));

        window.Content = control;
        Dispatcher.UIThread.RunJobs();
        Assert.True(ShowsContent(control));
        Assert.Equal("second", BodyIn(control)!.DataContext);
        window.Close();
    }

    [AvaloniaFact]
    public void Padding_AroundTheBody_IsInTheHeightAndMovesTheBody()
    {
        var control = NewControl();
        control.Padding = new Thickness(1, 2, 3, 4);
        var window = TestWindow.Show(new StackPanel { Children = { control } });

        Assert.Equal(BodyHeight + 6, control.Bounds.Height);
        Assert.Equal(new Rect(1, 2, control.Bounds.Width - 4, BodyHeight), BodyIn(control)!.Bounds);
        window.Close();
    }

    // The section gives the space below its last row, and the body of the card gives none. The corners are the corners of the card.
    [AvaloniaFact]
    public void Show_ASectionAtTheBottomOfTheBody_HasOneSpaceBelowItAndTheCornersOfTheCard()
    {
        var row = NewBody();
        var section = new ExpanderIndented { Header = "Section", Content = new StackPanelSections { Children = { row } } };
        var view = new UserControl { Content = new StackPanelSections { Children = { section } } };
        var card = new Card { Title = "Card", IsExpanded = true, Content = new ContentControlInTurn { Content = "text", ContentTemplate = new FuncDataTemplate<string>((_, _) => view) } };
        var window = TestWindow.Show(new StackPanel { Children = { card } }, 300, 600);

        var bottomOfTheRow = row.TranslatePoint(new Point(0, BodyHeight), card)!.Value.Y;
        Assert.Equal(Tokens.Get<double>("SpacingMD"), card.Bounds.Height - bottomOfTheRow, 3);
        Assert.Contains(":ends-round", section.Classes);
        Assert.False(view.ClipToBounds);
        window.Close();
    }

    // A card of a name with a dot holds a list of its own: "a.b,c" is the card a with the cards b and c in its body.
    private static Card CardOf(string name)
    {
        var parts = name.Split('.');
        object body = parts.Length == 1 ? name : NewList(new ObservableCollection<string>(parts[1].Split(',')));
        var template = parts.Length == 1 ? BodyTemplate() : null;
        return new Card { Title = parts[0], IsExpanded = !name.StartsWith("closed"), Content = new ContentControlInTurn { Content = body, ContentTemplate = template } };
    }

    private static ListCard NewList(ObservableCollection<string> source) =>
        new() { ItemsSource = source, ItemTemplate = new FuncDataTemplate<string>((name, _) => CardOf(name)) };

    private static (Window Window, ListCard List, ObservableCollection<string> Source) ShowList(params string[] names)
    {
        var source = new ObservableCollection<string>(names);
        var list = NewList(source);
        return (TestWindow.Show(new ScrollViewer { Content = list }, 400, 400), list, source);
    }

    private static Card CardIn(ListCard list, string title) => list.GetVisualDescendants().OfType<Card>().Single(card => card.Title == title);

    // The titles of the cards whose body shows.
    private static List<string> ShownBodies(ListCard list) =>
        list.GetVisualDescendants().OfType<Card>()
            .Where(card => card.GetVisualDescendants().OfType<ContentControlInTurn>().FirstOrDefault() is { IsEffectivelyVisible: true, Bounds.Height: >= BodyHeight })
            .Select(card => card.Title).ToList();

    [AvaloniaFact]
    public void Show_AnotherList_ShowsTheHeadersThenTheBodies()
    {
        var (window, list, _) = ShowList("one", "two");

        for (var call = 0; call < 2; call++)
        {
            list.ItemsSource = new ObservableCollection<string> { "three", "closed", "four.five,six" };
            RunFirstFrame();
            Assert.Equal(["three", "closed", "four"], list.GetVisualDescendants().OfType<Card>().Select(card => card.Title));
            Assert.Empty(ShownBodies(list));

            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["three", "four", "five", "six"], ShownBodies(list));
        }
        window.Close();
    }

    [AvaloniaFact]
    public void Open_AClosedCard_ShowsItsBodyInTheSameFrame()
    {
        var (window, list, _) = ShowList("one", "closed");
        Assert.Empty(CardIn(list, "closed").GetVisualDescendants().OfType<ContentControlInTurn>());

        CardIn(list, "closed").IsExpanded = true;
        RunFirstFrame();

        Assert.Equal(["one", "closed"], ShownBodies(list));
        window.Close();
    }

    [AvaloniaFact]
    public void Open_AClosedCardWithCards_ShowsTheirHeadersThenTheirBodies()
    {
        var (window, list, _) = ShowList("one", "closed.two,three");

        CardIn(list, "closed").IsExpanded = true;
        RunFirstFrame();
        Assert.NotNull(CardIn(list, "two"));
        Assert.DoesNotContain("two", ShownBodies(list));

        Dispatcher.UIThread.RunJobs();
        Assert.Equal(["one", "closed", "two", "three"], ShownBodies(list));
        window.Close();
    }

    [AvaloniaFact]
    public void Move_ACardWithCards_ShowsEveryBodyInTheSameFrame()
    {
        var (window, list, source) = ShowList("one.two,three", "four");

        for (var call = 0; call < 2; call++)
        {
            source.Move(0, 1);
            RunFirstFrame();

            Assert.Equal(["four", "one", "two", "three"], ShownBodies(list).OrderBy(name => name == "four" ? 0 : 1));
        }
        window.Close();
    }

    [AvaloniaFact]
    public void Add_ACard_ShowsItsBodyInTheSameFrame()
    {
        var (window, list, source) = ShowList("one");

        source.Add("two");
        RunFirstFrame();

        Assert.Equal(["one", "two"], ShownBodies(list));
        window.Close();
    }

    private static ObservableCollection<string> Names(int count) => new(Enumerable.Range(0, count).Select(number => $"name {number}"));

    [AvaloniaFact]
    public void ItemsSource_AnotherListWhenScrolledDown_KeepsTheScrollPlace()
    {
        const double place = 300;
        var (window, list, _) = ShowList([.. Names(12)]);
        var scroller = (ScrollViewer)window.Content!;
        scroller.Offset = new(0, place);
        Dispatcher.UIThread.RunJobs();
        var height = scroller.Extent.Height;

        for (var call = 0; call < 2; call++)
        {
            // The second change comes while the bodies of the first one wait.
            list.ItemsSource = Names(4);
            RunFirstFrame();
            Assert.Equal(place, scroller.Offset.Y);
            list.ItemsSource = Names(12);
            RunFirstFrame();
            Assert.Equal(place, scroller.Offset.Y);

            Dispatcher.UIThread.RunJobs();
            Assert.Equal(place, scroller.Offset.Y);
            Assert.Equal(height, scroller.Extent.Height);
        }
        window.Close();
    }

    [AvaloniaFact]
    public void ItemsSource_AShorterList_LeavesNoSpaceBelowIt()
    {
        var (window, list, _) = ShowList([.. Names(2)]);
        var scroller = (ScrollViewer)window.Content!;
        var height = list.DesiredSize.Height;

        for (var call = 0; call < 2; call++)
        {
            list.ItemsSource = Names(12);
            Dispatcher.UIThread.RunJobs();
            Assert.True(list.Bounds.Height > scroller.Viewport.Height);

            list.ItemsSource = Names(2);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(height, list.DesiredSize.Height);
        }
        window.Close();
    }
}
