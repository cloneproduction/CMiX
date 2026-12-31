// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Collection;

// The bodies of a new list come after the headers: first the bodies in view, then the others in idle moments. The body of a card that the user opens, adds or moves comes with its card.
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
            .Where(card => card.GetVisualDescendants().OfType<ContentControlInTurn>().FirstOrDefault() is { IsEffectivelyVisible: true } body && BodyIn(body) is { Bounds.Height: >= BodyHeight })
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

    // The jobs of the bodies in view, but no idle job.
    private static void RunBodiesInView() => Dispatcher.UIThread.RunJobs(DispatcherPriority.Background);

    private const double PlaceOfAnUnknownBody = 300;

    // A list in a scroll area. It writes the name of each body that it makes.
    private sealed class MadeBodies
    {
        public List<string> Names { get; } = [];
        public ListCard List { get; } = new();
        public Window Window { get; }
        public ScrollViewer Scroller => (ScrollViewer)Window.Content!;

        public MadeBodies(IEnumerable<string> names)
        {
            var body = new FuncDataTemplate<string>((name, _) =>
            {
                Names.Add(name);
                return NewBody();
            });
            List.ItemTemplate = new FuncDataTemplate<string>((name, _) =>
                new Card { Title = name, IsExpanded = !name.StartsWith("closed"), Content = new ContentControlInTurn { Content = name, ContentTemplate = body } });
            List.ItemsSource = names;
            Window = TestWindow.Show(new ScrollViewer { Content = List }, 400, 400);
        }

        // The cards that have a part in view, from the top.
        public List<string> InView() => List.GetVisualDescendants().OfType<Card>()
            .Where(card => new Rect(Scroller.Bounds.Size).Intersects(new Rect(card.TranslatePoint(default, Scroller)!.Value, card.Bounds.Size)))
            .Select(card => card.Title).ToList();
    }

    [AvaloniaFact]
    public void Show_AListThatIsHigherThanTheView_MakesTheBodiesInViewThenTheOthersFromTheTop()
    {
        var bodies = new MadeBodies([]);

        bodies.List.ItemsSource = Names(10);
        RunFirstFrame();
        Assert.Empty(bodies.Names);
        Assert.Equal(["name 0", "name 1"], bodies.InView());

        RunBodiesInView();
        Assert.NotEmpty(bodies.Names);
        Assert.Subset(bodies.Names.ToHashSet(), bodies.InView().ToHashSet());
        Assert.True(bodies.Names.Count < 10);

        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Names(10), bodies.Names);
        bodies.Window.Close();
    }

    [AvaloniaFact]
    public void ItemsSource_AnotherListWhenScrolledDown_MakesTheBodiesInViewFirst()
    {
        var bodies = new MadeBodies(Names(20));
        bodies.Scroller.ScrollToEnd();
        Dispatcher.UIThread.RunJobs();

        for (var call = 0; call < 2; call++)
        {
            bodies.Names.Clear();
            bodies.List.ItemsSource = Names(20);
            RunBodiesInView();
            var first = bodies.Names.ToList();
            Assert.Subset(first.ToHashSet(), bodies.InView().ToHashSet());
            Assert.DoesNotContain("name 0", first);

            Dispatcher.UIThread.RunJobs();
            Assert.Equal([.. first, .. Names(20).Except(first)], bodies.Names);
        }
        bodies.Window.Close();
    }

    [AvaloniaFact]
    public void Scroll_ToABodyThatWaits_MakesItBeforeTheIdleBodies()
    {
        var bodies = new MadeBodies([]);
        bodies.List.ItemsSource = Names(20);
        RunBodiesInView();
        Assert.DoesNotContain("name 19", bodies.Names);

        bodies.Scroller.ScrollToEnd();
        RunBodiesInView();
        Assert.Contains("name 19", bodies.Names);
        Assert.DoesNotContain("name 10", bodies.Names);

        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Names(20).Order(), bodies.Names.Order());
        bodies.Window.Close();
    }

    [AvaloniaFact]
    public void Change_ACardOutOfView_ShowsItsBodyInTheSameFrame()
    {
        var names = Names(20);
        names.Add("closed");
        var bodies = new MadeBodies(names);

        CardIn(bodies.List, "closed").IsExpanded = true;
        RunFirstFrame();
        Assert.Contains("closed", ShownBodies(bodies.List));

        names.Add("new");
        RunFirstFrame();
        Assert.Contains("new", ShownBodies(bodies.List));

        names.Move(0, 15);
        RunFirstFrame();
        Assert.Contains("name 0", ShownBodies(bodies.List));
        Assert.DoesNotContain("new", bodies.InView());
        bodies.Window.Close();
    }

    [AvaloniaFact]
    public void Show_AListInABody_MakesItsBodiesInViewBeforeTheIdleBodies()
    {
        var (window, list, _) = ShowList();

        list.ItemsSource = new ObservableCollection<string> { "outer.a,b,c,d,e,f,g,h,i,j,k,l", "last" };
        RunBodiesInView();
        var first = ShownBodies(list);
        Assert.Contains("a", first);
        Assert.DoesNotContain("l", first);
        Assert.DoesNotContain("last", first);

        Dispatcher.UIThread.RunJobs();
        Assert.Equal(14, ShownBodies(list).Count);
        window.Close();
    }

    [AvaloniaFact]
    public void ItemsSource_AnotherListWhileBodiesWait_MakesNoBodyOfTheOldList()
    {
        var bodies = new MadeBodies([]);
        bodies.List.ItemsSource = new[] { "old 0", "old 1", "old 2", "old 3" };
        RunFirstFrame();

        bodies.List.ItemsSource = Names(4);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Names(4), bodies.Names);
        bodies.Window.Close();
    }

    [AvaloniaFact]
    public void Remove_AnItemWhileItsBodyWaits_MakesNoBody()
    {
        var bodies = new MadeBodies([]);
        var names = Names(4);
        bodies.List.ItemsSource = names;
        RunFirstFrame();

        names.RemoveAt(3);
        names.RemoveAt(0);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(["name 1", "name 2"], bodies.Names);
        bodies.Window.Close();
    }

    [AvaloniaFact]
    public void Close_TheWindowWhileBodiesWait_MakesNoBodyAndLetsGoOfTheControls()
    {
        var names = new List<string>();
        var waiting = CloseWhileBodiesWait(names);

        Assert.Empty(names);
        Assert.Equal(4, waiting.Count);
        Assert.All(waiting, control => TestWindow.AssertCollected(control, "A control that waited is still in memory."));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<WeakReference> CloseWhileBodiesWait(List<string> made)
    {
        var bodies = new MadeBodies([]);
        bodies.List.ItemsSource = Names(4);
        RunFirstFrame();
        var waiting = bodies.List.GetVisualDescendants().OfType<ContentControlInTurn>().Select(control => new WeakReference(control)).ToList();

        bodies.Window.Close();
        Dispatcher.UIThread.RunJobs();
        made.AddRange(bodies.Names);
        return waiting;
    }

    [AvaloniaFact]
    public void Content_NullWhileTheBodyWaits_MakesNoBodyAndTakesNoPlace()
    {
        var made = 0;
        var control = NewControl();
        control.ContentTemplate = new FuncDataTemplate<string>((_, _) =>
        {
            made++;
            return NewBody();
        });
        var window = TestWindow.Show(new Panel());
        window.Content = new StackPanel { Children = { control } };
        RunFirstFrame();
        Assert.Equal(PlaceOfAnUnknownBody, control.Bounds.Height);

        control.Content = null;
        RunFirstFrame();
        Assert.Equal(0, control.Bounds.Height);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, made);

        control.Content = "again";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, made);
        Assert.True(ShowsContent(control));
        window.Close();
    }

    [AvaloniaFact]
    public void Attach_AgainWhileTheBodyWaits_MakesOneBody()
    {
        var bodies = new MadeBodies([]);
        bodies.List.ItemsSource = Names(4);
        var scroller = bodies.Scroller;

        for (var call = 0; call < 2; call++)
        {
            RunFirstFrame();
            bodies.Window.Content = null;
            RunFirstFrame();
            bodies.Window.Content = scroller;
        }
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Names(4), bodies.Names);
        bodies.Window.Close();
    }

    [AvaloniaFact]
    public void Attach_AnItemWithNoView_HasAPlaceOnlyUntilItsTurn()
    {
        var empty = new ContentControlInTurn { Content = new ItemWithNoView() };
        var window = TestWindow.Show(new Panel());

        window.Content = new StackPanel { Children = { empty } };
        RunFirstFrame();
        Assert.Equal(PlaceOfAnUnknownBody, empty.Bounds.Height);

        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, empty.Bounds.Height);
        window.Close();
    }

    private sealed record Item(double Height);
    private sealed record OtherItem(double Height);
    private sealed record ThirdItem(double Height);
    private sealed record UnknownItem;

    private static ContentControlInTurn ControlOf(object item) => new() { Content = item, ContentTemplate = new FuncDataTemplate<object>((data, _) => ViewOf(data)) };

    private static Control ViewOf(object item) => item switch
    {
        Item shown => new Border { Height = shown.Height },
        OtherItem shown => new Border { Height = shown.Height },
        ThirdItem shown => new Border { Height = shown.Height },
        _ => NewBody()
    };

    // The heights of the places, before a body is in.
    private static List<double> PlacesOf(ScrollViewer scroller, params object[] items)
    {
        var controls = items.Select(ControlOf).ToList();
        var stack = new StackPanel();
        stack.Children.AddRange(controls);
        scroller.Content = stack;
        RunFirstFrame();
        Assert.All(controls, control => Assert.Null(BodyIn(control)));
        return controls.Select(control => control.Bounds.Height).ToList();
    }

    [AvaloniaFact]
    public void Place_OfABodyThatWasNeverMade_HasTheLastHeightOfItsTypeElseTheMiddleElse300()
    {
        var scroller = new ScrollViewer();
        var window = TestWindow.Show(scroller);

        Assert.Equal([PlaceOfAnUnknownBody], PlacesOf(scroller, new Item(40)));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal([40, 40], PlacesOf(scroller, new Item(60), new OtherItem(100)));
        Dispatcher.UIThread.RunJobs();
        PlacesOf(scroller, new ThirdItem(500));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal([60, 100, 500, 100], PlacesOf(scroller, new Item(1), new OtherItem(1), new ThirdItem(1), new UnknownItem()));
        window.Close();
    }

    [AvaloniaFact]
    public void Place_OfABodyThatWaits_TakesTheHeightOfABodyOfItsTypeThatComes()
    {
        var scroller = new ScrollViewer();
        var window = TestWindow.Show(scroller);

        PlacesOf(scroller, new Item(250), new Item(250), new Item(250), new Item(250));
        RunBodiesInView();

        var last = (ContentControlInTurn)((StackPanel)scroller.Content!).Children[^1];
        Assert.Null(BodyIn(last));
        Assert.Equal(250, last.Bounds.Height);
        window.Close();
    }

    [AvaloniaFact]
    public void Place_ThatGrowsIntoTheView_GetsItsBodyBeforeTheIdleBodies()
    {
        var (above, inView, below) = (ControlOf(new Item(1000)), ControlOf(new Item(1000)), ControlOf(new Item(1000)));
        var stack = new StackPanel { Children = { new Border { Height = 5000 } } };
        var scroller = new ScrollViewer { Content = stack };
        var window = TestWindow.Show(scroller);
        scroller.Offset = new Vector(0, 400);
        RunFirstFrame();

        stack.Children.InsertRange(0, [above, new Border { Height = 150 }, inView]);
        stack.Children.Add(below);
        RunBodiesInView();

        Assert.Equal(400, scroller.Offset.Y);
        Assert.NotNull(BodyIn(inView));
        Assert.NotNull(BodyIn(above));
        Assert.Null(BodyIn(below));
        window.Close();
    }

    [AvaloniaFact]
    public void Place_InAPanelOfAnotherWidth_FollowsTheBodiesInTheWindow()
    {
        const double area = 40000;
        var template = new FuncDataTemplate<string>((_, _) => new PanelThatWraps(area));
        var controls = Enumerable.Range(0, 8).Select(_ => new ContentControlInTurn { Content = "text", ContentTemplate = template }).ToList();
        var stack = new StackPanel();
        stack.Children.AddRange(controls);
        var window = TestWindow.Show(new Panel());
        window.Content = new ScrollViewer { Content = stack };
        RunBodiesInView();
        Assert.Null(BodyIn(controls[^1]));

        foreach (var width in new[] { 200d, 400d })
        {
            window.Width = width;
            RunFirstFrame();
            Assert.Null(BodyIn(controls[^1]));
            var height = controls[0].Bounds.Height;
            Assert.Equal(area / width, height, 10d);
            Assert.Equal(height, controls[^1].Bounds.Height);
        }
        window.Close();
    }

    // It is higher in a narrow panel, as a text that wraps.
    private sealed class PanelThatWraps(double area) : Panel
    {
        protected override Size MeasureOverride(Size availableSize) => new(0, area / availableSize.Width);
    }

    // The body of a card gives no space below a section that ends it, so the place of the body is smaller by this space.
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Place_OfTheRightHeight_GivesTheCardTheSameHeightAsTheBody(bool endsWithASection)
    {
        var template = new FuncDataTemplate<string>((_, _) =>
        {
            Control last = NewBody();
            if (endsWithASection)
                last = new ExpanderIndented { Header = "Section", Content = new StackPanelSections { Children = { last } } };
            return new UserControl { Content = new StackPanelSections { Children = { NewBody(), last } } };
        });
        var list = new ListCard
        {
            ItemTemplate = new FuncDataTemplate<string>((name, _) =>
                new Card { Title = name, IsExpanded = true, Content = new ContentControlInTurn { Content = name, ContentTemplate = template } })
        };
        var window = TestWindow.Show(new ScrollViewer { Content = list });
        list.ItemsSource = new[] { "first" };
        Dispatcher.UIThread.RunJobs();

        for (var call = 0; call < 2; call++)
        {
            list.ItemsSource = new[] { "second" };
            RunFirstFrame();
            Assert.Empty(ShownBodies(list));
            var place = CardIn(list, "second").Bounds.Height;

            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["second"], ShownBodies(list));
            Assert.Equal(0, CardIn(list, "second").Bounds.Height - place);
        }
        window.Close();
    }

    [AvaloniaFact]
    public void Detach_AListThatHoldsItsHeight_ReleasesIt()
    {
        var (window, list, _) = ShowList([.. Names(12)]);
        var scroller = window.Content;
        var items = list.GetVisualDescendants().OfType<ItemsControl>().First(control => control.Name == "items");
        list.ItemsSource = Names(2);
        RunFirstFrame();
        Assert.True(items.IsSet(Layoutable.MinHeightProperty));

        window.Content = null;
        Assert.False(items.IsSet(Layoutable.MinHeightProperty));
        window.Content = scroller;
        Dispatcher.UIThread.RunJobs();

        Assert.False(items.IsSet(Layoutable.MinHeightProperty));
        Assert.Equal(2, ShownBodies(list).Count);
        window.Close();
    }
}
