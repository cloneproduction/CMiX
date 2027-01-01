// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Drag;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Controls.Collection;

// The bodies near the view come after the first frame, and no other body is made. The body of a card that the user adds or moves near the view comes in the same frame.
public class ContentControlNearViewTests
{
    private const double BodyHeight = 50;

    private static ContentControlNearView NewControl() => new() { Content = "text", ContentTemplate = BodyTemplate() };

    private static FuncDataTemplate<string> BodyTemplate() => new((_, _) => NewBody());

    private static Border NewBody() => new() { Height = BodyHeight };

    // The jobs down to the input: the layout is done, and the frame can draw.
    private static void RunFirstFrame() => Dispatcher.UIThread.RunJobs(DispatcherPriority.Input);

    private static Control? BodyIn(ContentControlNearView control) => control.GetVisualChildren().OfType<Control>().SingleOrDefault();

    // The body that the control made, in the window or out of it.
    private static Control? MadeBodyOf(ContentControlNearView control) => control.GetLogicalChildren().OfType<Control>().SingleOrDefault();

    private static bool IsKept(ContentControlNearView control) => BodyIn(control) is null && MadeBodyOf(control) is not null;

    private static bool ShowsContent(ContentControlNearView control) => control.IsEffectivelyVisible && BodyIn(control) is Border { Bounds.Height: BodyHeight };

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
        var (first, empty, last) = (NewControl(), new ContentControlNearView { Content = new ItemWithNoView() }, NewControl());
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
        var control = new ContentControlNearView { Content = NewBody(), DataContext = "around" };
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
        var card = new Card { Title = "Card", IsExpanded = true, Content = new ContentControlNearView { Content = "text", ContentTemplate = new FuncDataTemplate<string>((_, _) => view) } };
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
        return new Card { Title = parts[0], IsExpanded = !name.StartsWith("closed"), Content = new ContentControlNearView { Content = body, ContentTemplate = template } };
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
            .Where(card => card.GetVisualDescendants().OfType<ContentControlNearView>().FirstOrDefault() is { IsEffectivelyVisible: true } body && BodyIn(body) is { Bounds.Height: >= BodyHeight })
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

    // The card has its full height after one layout.
    private static void OpenWithNoAnimation(Card card)
    {
        foreach (var collapse in card.GetVisualDescendants().OfType<PanelCollapse>())
            collapse.Transitions = null;
        card.IsExpanded = true;
    }

    [AvaloniaFact]
    public void Open_AClosedCard_ShowsItsBodyInTheSameFrame()
    {
        var (window, list, _) = ShowList("one", "closed");
        Assert.Empty(CardIn(list, "closed").GetVisualDescendants().OfType<ContentControlNearView>());

        OpenWithNoAnimation(CardIn(list, "closed"));
        RunFirstFrame();

        Assert.Equal(["one", "closed"], ShownBodies(list));
        window.Close();
    }

    [AvaloniaFact]
    public void Open_AClosedCardWithCards_ShowsTheirHeadersThenTheirBodies()
    {
        var (window, list, _) = ShowList("one", "closed.two,three");

        OpenWithNoAnimation(CardIn(list, "closed"));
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

    // The jobs of the bodies near the view.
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
                new Card { Title = name, IsExpanded = !name.StartsWith("closed"), Content = new ContentControlNearView { Content = name, ContentTemplate = body } });
            List.ItemsSource = names;
            Window = TestWindow.Show(new ScrollViewer { Content = List }, 400, 400);
        }

        // The cards that have a part in view, from the top.
        public List<string> InView() => List.GetVisualDescendants().OfType<Card>()
            .Where(card => new Rect(Scroller.Bounds.Size).Intersects(new Rect(card.TranslatePoint(default, Scroller)!.Value, card.Bounds.Size)))
            .Select(card => card.Title).ToList();
    }

    [AvaloniaFact]
    public void Show_AListThatIsHigherThanTheView_MakesOnlyTheBodiesNearTheView()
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
        var made = bodies.Names.ToList();

        Dispatcher.UIThread.RunJobs();
        Assert.Equal(made, bodies.Names);
        bodies.Window.Close();
    }

    [AvaloniaFact]
    public void ItemsSource_AnotherListWhenScrolledDown_MakesOnlyTheBodiesNearTheView()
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
            Assert.Equal(first, bodies.Names);
        }
        bodies.Window.Close();
    }

    [AvaloniaFact]
    public void Scroll_ToABodyThatWaits_MakesItAndNoBodyBetween()
    {
        var bodies = new MadeBodies([]);
        bodies.List.ItemsSource = Names(20);
        RunBodiesInView();
        Assert.DoesNotContain("name 19", bodies.Names);

        bodies.Scroller.ScrollToEnd();
        RunBodiesInView();
        Assert.Contains("name 19", bodies.Names);

        Dispatcher.UIThread.RunJobs();
        Assert.DoesNotContain("name 10", bodies.Names);
        bodies.Window.Close();
    }

    [AvaloniaFact]
    public void Change_TheList_ShowsABodyNearTheViewInTheSameFrameAndMakesNoOther()
    {
        var names = Names(20);
        var bodies = new MadeBodies(names);
        var made = bodies.Names.ToList();

        names.Add("new");
        names.Move(17, 18);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(made, bodies.Names);

        names.Insert(0, "first");
        RunFirstFrame();
        Assert.Contains("first", ShownBodies(bodies.List));

        names.Move(20, 1);
        RunFirstFrame();
        Assert.Contains("name 19", ShownBodies(bodies.List));
        Assert.Equal([.. made, "first", "name 19"], bodies.Names);
        bodies.Window.Close();
    }

    [AvaloniaFact]
    public void Show_AListInABody_MakesOnlyItsBodiesNearTheView()
    {
        var (window, list, _) = ShowList();

        list.ItemsSource = new ObservableCollection<string> { "outer.a,b,c,d,e,f,g,h,i,j,k,l", "last" };
        RunBodiesInView();
        var first = ShownBodies(list);
        Assert.Contains("a", first);

        Dispatcher.UIThread.RunJobs();
        Assert.Equal(first, ShownBodies(list));
        var controls = list.GetVisualDescendants().OfType<ContentControlNearView>().ToList();
        Assert.Equal(14, controls.Count);
        Assert.Null(MadeBodyOf(controls.Single(control => control.Content is "l")));
        Assert.Null(MadeBodyOf(controls.Single(control => control.Content is "last")));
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
        var waiting = bodies.List.GetVisualDescendants().OfType<ContentControlNearView>().Select(control => new WeakReference(control)).ToList();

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
        var empty = new ContentControlNearView { Content = new ItemWithNoView() };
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
    private sealed record ItemOfItems(params object[] Items);
    private sealed record ItemOfAnItem(ItemOfItems Item);
    private sealed record ItemOfAList(params object[] Items);

    private static ContentControlNearView ControlOf(object item) => new() { Content = item, ContentTemplate = new FuncDataTemplate<object>((data, _) => ViewOf(data)) };

    private static Control ViewOf(object item) => item switch
    {
        Item shown => new Border { Height = shown.Height },
        OtherItem shown => new Border { Height = shown.Height },
        ThirdItem shown => new Border { Height = shown.Height },
        ItemOfItems shown => StackOf(shown.Items),
        ItemOfAnItem shown => StackOf(shown.Item),
        ItemOfAList shown => new ListCard { ItemsSource = shown.Items, ItemTemplate = new FuncDataTemplate<object>((data, _) => new Card { IsExpanded = true, Content = ControlOf(data) }) },
        _ => NewBody()
    };

    private static StackPanel StackOf(params object[] items)
    {
        var stack = new StackPanel();
        stack.Children.AddRange(items.Select(ControlOf));
        return stack;
    }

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

        var last = (ContentControlNearView)((StackPanel)scroller.Content!).Children[^1];
        Assert.Null(BodyIn(last));
        Assert.Equal(250, last.Bounds.Height);
        window.Close();
    }

    private const double PlaceOfAnUnknownClosedCard = 24;
    private const double OpenHeight = 200;

    // A place that holds a whole card. Its body is as high as the card is in its state.
    private static ContentControlNearView CardPlaceOf(object item, double openHeight, bool isOpen)
    {
        var place = new ContentControlNearView { Content = item, IsOpen = isOpen };
        place.ContentTemplate = new FuncDataTemplate<object>((_, _) =>
        {
            var card = new Border { Height = HeightOf(place.IsOpen) };
            place.PropertyChanged += (_, e) =>
            {
                if (e.Property == ContentControlNearView.IsOpenProperty)
                    card.Height = HeightOf(place.IsOpen);
            };
            return card;
        });
        return place;

        double HeightOf(bool open) => open ? openHeight : PlaceOfAnUnknownClosedCard + 6;
    }

    // The heights of the places, before a card is in.
    private static List<double> ShowCardPlaces(ScrollViewer scroller, params ContentControlNearView[] places)
    {
        var stack = new StackPanel();
        stack.Children.AddRange(places);
        scroller.Content = stack;
        RunFirstFrame();
        Assert.All(places, place => Assert.Null(BodyIn(place)));
        return places.Select(place => place.Bounds.Height).ToList();
    }

    [AvaloniaFact]
    public void Place_OfAClosedCardOfAnUnknownType_HasTheHeightOfAClosedCard()
    {
        var card = new Card { Title = "Card", IsExpanded = false };
        var window = TestWindow.Show(new StackPanel { Children = { card } });

        Assert.Equal(card.Bounds.Height, new CardHeights().HeightFor(ClosedPlaceOf(new Item(1))));
        window.Close();
    }

    [AvaloniaFact]
    public void Place_OfAnOpenOrAClosedCard_HasTheLastHeightOfItsState()
    {
        const double closedHeight = PlaceOfAnUnknownClosedCard + 6;
        var scroller = new ScrollViewer();
        var window = TestWindow.Show(scroller);

        Assert.Equal([PlaceOfAnUnknownBody, PlaceOfAnUnknownClosedCard],
            ShowCardPlaces(scroller, CardPlaceOf(new Item(1), OpenHeight, true), CardPlaceOf(new Item(1), OpenHeight, false)));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal([OpenHeight, closedHeight, OpenHeight, closedHeight],
            ShowCardPlaces(scroller, CardPlaceOf(new Item(1), 1, true), CardPlaceOf(new Item(1), 1, false),
                CardPlaceOf(new UnknownItem(), 1, true), CardPlaceOf(new UnknownItem(), 1, false)));
        window.Close();
    }

    private static ContentControlNearView OpenPlaceOf(object item) => new() { Content = item };

    private static ContentControlNearView ClosedPlaceOf(object item) => new() { Content = item, IsOpen = false };

    // Puts the place into the body of another place.
    private static ContentControlNearView Inside(ContentControlNearView place)
    {
        var outer = new ContentControlNearView { Content = place };
        outer.ShowNow();
        Assert.Same(outer, place.GetVisualParent());
        return place;
    }

    [AvaloniaFact]
    public void HeightFor_APlaceWithNoHeight_TakesItsTypeAtTheOtherDepthElseTheMiddleOfItsStateAndDepth()
    {
        var heights = new CardHeights();
        heights.Keep(OpenPlaceOf(new Item(1)), 900);
        heights.Keep(Inside(OpenPlaceOf(new OtherItem(1))), 100);
        heights.Keep(Inside(ClosedPlaceOf(new OtherItem(1))), 30);

        Assert.Equal(900, heights.HeightFor(Inside(OpenPlaceOf(new Item(1)))));
        Assert.Equal(30, heights.HeightFor(ClosedPlaceOf(new OtherItem(1))));
        Assert.Equal(900, heights.HeightFor(OpenPlaceOf(new ThirdItem(1))));
        Assert.Equal(100, heights.HeightFor(Inside(OpenPlaceOf(new ThirdItem(1)))));
        Assert.Equal(30, heights.HeightFor(Inside(ClosedPlaceOf(new Item(1)))));
        Assert.Equal(PlaceOfAnUnknownClosedCard, heights.HeightFor(ClosedPlaceOf(new Item(1))));
    }

    [AvaloniaFact]
    public void IsOpen_ChangedWhileTheCardWaits_GivesThePlaceTheHeightOfTheNewState()
    {
        var scroller = new ScrollViewer();
        var window = TestWindow.Show(scroller);
        var place = CardPlaceOf(new Item(1), OpenHeight, true);
        Assert.Equal([PlaceOfAnUnknownBody], ShowCardPlaces(scroller, place));

        place.IsOpen = false;
        RunFirstFrame();

        Assert.Null(BodyIn(place));
        Assert.Equal(PlaceOfAnUnknownClosedCard, place.Bounds.Height);
        window.Close();
    }

    // The card at 0 is above the view, and the card at 5 is in view.
    [AvaloniaFact]
    public void IsOpen_ChangedWhileTheCardIsOutOfTheWindow_GivesThePlaceTheHeightOfTheNewStateAndTheCardInViewStays()
    {
        const double closedHeight = PlaceOfAnUnknownClosedCard + 6;
        var (window, scroller, places) = ShowControls([.. Enumerable.Range(0, 12).Select(number => CardPlaceOf(new Item(1), OpenHeight, number != 1))]);
        ScrollTo(scroller, places[5].Bounds.Y - 10);
        var card = MadeBodyOf(places[0]);
        Assert.True(IsKept(places[0]));

        foreach (var (isOpen, height) in new[] { (false, closedHeight), (true, OpenHeight), (false, closedHeight) })
        {
            places[0].IsOpen = isOpen;
            scroller.UpdateLayout();
            Assert.Equal(height, places[0].Bounds.Height);
            Assert.Equal(10, TopInView(scroller, places[5]));

            Dispatcher.UIThread.RunJobs();
            Assert.True(IsKept(places[0]));
            Assert.Equal(10, TopInView(scroller, places[5]));
        }

        ScrollTo(scroller, 0);
        Assert.Same(card, BodyIn(places[0]));
        Assert.Equal(closedHeight, places[0].Bounds.Height);
        window.Close();
    }

    // The state of the first place changed while its card was out, so its own height is not known any more. The second place keeps its own height.
    [AvaloniaFact]
    public void Height_OfACardInViewChanges_IsFollowedOnlyByAKeptCardWithNoHeightOfItsOwn()
    {
        const double newHeight = 260;
        var (window, scroller, places) = ShowControls([.. Enumerable.Range(0, 12).Select(_ => CardPlaceOf(new Item(1), OpenHeight, true))]);
        ScrollTo(scroller, places[5].Bounds.Y - 10);
        places[0].IsOpen = false;
        places[0].IsOpen = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(IsKept(places[0]) && IsKept(places[1]));

        MadeBodyOf(places[5])!.Height = newHeight;
        scroller.UpdateLayout();

        Assert.Equal([newHeight, OpenHeight, newHeight], new[] { places[0], places[1], places[5] }.Select(place => place.Bounds.Height));
        Assert.Equal(10, TopInView(scroller, places[5]));
        window.Close();
    }

    // There is a view of content below the card, so the scroll has its room when the last card is in.
    [AvaloniaTheory]
    [InlineData(4)]
    [InlineData(7)]
    public void Scroll_WhileOpenAndClosedCardsCome_KeepsTheCardInViewInItsPlace(int cardInView)
    {
        var scroller = new ScrollViewer();
        var window = TestWindow.Show(scroller);
        var places = Enumerable.Range(0, 12).Select(number => CardPlaceOf(new Item(1), OpenHeight, number % 2 == 0)).ToArray();
        ShowCardPlaces(scroller, places);
        scroller.Offset = new Vector(0, places[cardInView].Bounds.Y - 10);
        RunFirstFrame();

        Assert.Equal(0, LargestMoveWhileBodiesCome(scroller, places[cardInView]));
        Assert.All(places, place => Assert.Equal(place.IsOpen ? OpenHeight : PlaceOfAnUnknownClosedCard + 6, place.Bounds.Height));
        window.Close();
    }

    private sealed class PlaceThatCounts : ContentControlNearView
    {
        public int Measures { get; private set; }

        protected override Size MeasureOverride(Size availableSize)
        {
            Measures++;
            return base.MeasureOverride(availableSize);
        }
    }

    // Each card gives another height for the same type, so a card in the window that follows the other heights is measured again and again.
    [AvaloniaFact]
    public void Measure_TwoCardsOfOneTypeWithTwoHeightsInView_EndsTheLayout()
    {
        var (first, second) = (new Border { Height = 60 }, new Border { Height = 90 });
        PlaceThatCounts PlaceOf(Control card) => new() { Content = "text", ContentTemplate = new FuncDataTemplate<string>((_, _) => card) };
        var places = new[] { PlaceOf(first), PlaceOf(second) };
        var (window, scroller, _) = ShowControls(places);
        var before = places.Select(place => place.Measures).ToList();

        first.Height = 70;
        second.Height = 100;
        scroller.UpdateLayout();

        Assert.Equal([1, 1], places.Select((place, i) => place.Measures - before[i]));
        Assert.Equal([70, 100], places.Select(place => place.Bounds.Height));
        Assert.All(places, place => Assert.NotNull(BodyIn(place)));
        window.Close();
    }

    // The place above the view has no height of its own, so it grows with the body in view.
    [AvaloniaFact]
    public void Place_AboveTheViewThatGrowsWithItsType_LeavesTheBodyInViewInItsPlace()
    {
        var (above, inView, below) = (ControlOf(new Item(1000)), ControlOf(new Item(PlaceOfAnUnknownBody)), ControlOf(new Item(1000)));
        var stack = new StackPanel { Children = { new Border { Height = 5000 } } };
        var scroller = new ScrollViewer { Content = stack };
        var window = TestWindow.Show(scroller);
        scroller.Offset = new Vector(0, 400);
        RunFirstFrame();

        stack.Children.InsertRange(0, [above, new Border { Height = 150 }, inView]);
        stack.Children.Add(below);
        Dispatcher.UIThread.RunJobs();
        Assert.Null(BodyIn(above));
        var top = TopInView(scroller, inView);

        // The body in view grows, as when the user opens a section, and the places of its type grow with it.
        BodyIn(inView)!.Height = 1000;
        scroller.UpdateLayout();

        Assert.Equal(1000, above.Bounds.Height);
        Assert.Equal(top, TopInView(scroller, inView));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(top, TopInView(scroller, inView));
        Assert.Null(MadeBodyOf(above));
        Assert.Null(MadeBodyOf(below));
        window.Close();
    }

    [AvaloniaFact]
    public void Place_InAPanelOfAnotherWidth_FollowsTheBodiesInTheWindow()
    {
        const double area = 40000;
        var template = new FuncDataTemplate<string>((_, _) => new PanelThatWraps(area));
        var controls = Enumerable.Range(0, 8).Select(_ => new ContentControlNearView { Content = "text", ContentTemplate = template }).ToList();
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

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Place_OfAKnownType_HasTheHeightOfItsCard(bool endsWithASection)
    {
        var template = new FuncDataTemplate<string>((_, _) =>
        {
            Control last = NewBody();
            if (endsWithASection)
                last = new ExpanderIndented { Header = "Section", Content = new StackPanelSections { Children = { last } } };
            return new Card { Title = "Card", IsExpanded = true, Content = new UserControl { Content = new StackPanelSections { Children = { NewBody(), last } } } };
        });
        var list = new ListCard
        {
            ItemTemplate = new FuncDataTemplate<string>((name, _) => new ContentControlNearView { Content = name, ContentTemplate = template })
        };
        var window = TestWindow.Show(new ScrollViewer { Content = list });
        list.ItemsSource = new[] { "first" };
        Dispatcher.UIThread.RunJobs();

        for (var call = 0; call < 2; call++)
        {
            list.ItemsSource = new[] { "second" };
            RunFirstFrame();
            var place = list.GetVisualDescendants().OfType<ContentControlNearView>().Single();
            Assert.Null(BodyIn(place));
            var height = place.Bounds.Height;

            Dispatcher.UIThread.RunJobs();
            Assert.NotNull(place.Card);
            Assert.Equal(height, place.Bounds.Height);
            Assert.Equal(height, place.Card.Bounds.Height);
        }
        window.Close();
    }

    // Shows the item in a scroll area that knows the height of the known item, before the body of the item is in.
    private static (Window Window, ContentControlNearView Outer) ShowAfter(object? known, object item)
    {
        var scroller = new ScrollViewer();
        var window = TestWindow.Show(scroller);
        if (known is not null)
            scroller.Content = StackOf(known);
        Dispatcher.UIThread.RunJobs();

        var stack = StackOf(item);
        scroller.Content = stack;
        return (window, (ContentControlNearView)stack.Children[0]);
    }

    private static List<ContentControlNearView> ControlsIn(ContentControlNearView outer) => outer.GetVisualDescendants().OfType<ContentControlNearView>().ToList();

    private static double KeptHeightOf(ContentControlNearView control) => CardHeights.Around(control).HeightFor(control);

    [AvaloniaFact]
    public void Height_OfABodyWithAListOfAnUnknownType_StaysBoundedWhileTheBodiesOfTheListCome()
    {
        object[] items = [new Item(50), new OtherItem(80), new ThirdItem(120), new Item(50), new Item(50)];
        var (window, outer) = ShowAfter(null, new ItemOfAList(items));
        var largest = 0d;
        void OnLayoutUpdated(object? sender, EventArgs e) => largest = Math.Max(largest, outer.Bounds.Height);

        // Every body is near the view.
        window.Height = 5000;
        outer.LayoutUpdated += OnLayoutUpdated;
        Dispatcher.UIThread.RunJobs();
        outer.LayoutUpdated -= OnLayoutUpdated;

        Assert.All(ControlsIn(outer), control => Assert.NotNull(MadeBodyOf(control)));
        var bound = outer.Bounds.Height + items.Length * PlaceOfAnUnknownBody;
        Assert.True(largest <= bound, $"The largest height is {largest}, the bound is {bound}.");
        Assert.Equal(outer.Bounds.Height, KeptHeightOf(outer));
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Height_OfABodyWithBodiesThatWait_IsKeptWithTheirPlaces(bool threeLevels)
    {
        const double height = 1000;
        var items = new ItemOfItems(new Item(height), new Item(height), new Item(height));
        var (window, outer) = ShowAfter(new Item(height), threeLevels ? new ItemOfAnItem(items) : items);

        Dispatcher.UIThread.RunJobs();
        Assert.Null(MadeBodyOf(ControlsIn(outer)[^1]));
        Assert.Equal(3 * height, outer.Bounds.Height);
        Assert.Equal(3 * height, KeptHeightOf(outer));
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData("removed", false)]
    [InlineData("removed", true)]
    [InlineData("no content", false)]
    [InlineData("no content", true)]
    [InlineData("other content", false)]
    [InlineData("other content", true)]
    [InlineData("hidden", false)]
    [InlineData("hidden", true)]
    [InlineData("attached again", false)]
    [InlineData("attached again", true)]
    public void Height_OfABodyWhoseInnerItemChangesWhileItWaits_FollowsTheChange(string change, bool threeLevels)
    {
        const double height = 1000;
        var items = new ItemOfItems(new Item(height), new Item(height), new Item(height));
        var (window, outer) = ShowAfter(new Item(height), threeLevels ? new ItemOfAnItem(items) : items);
        RunBodiesInView();
        var last = ControlsIn(outer)[^1];
        var around = (StackPanel)last.Parent!;
        Assert.Null(BodyIn(last));

        switch (change)
        {
            case "removed":
                around.Children.Remove(last);
                break;
            case "no content":
                last.Content = null;
                break;
            case "other content":
                last.Content = new UnknownItem();
                last.IsOpen = false;
                break;
            case "hidden":
                last.IsVisible = false;
                break;
            default:
                var scroller = window.Content;
                window.Content = null;
                RunFirstFrame();
                window.Content = scroller;
                break;
        }
        Dispatcher.UIThread.RunJobs();

        var expected = change switch { "attached again" => 3 * height, "other content" => 2 * height + PlaceOfAnUnknownClosedCard, _ => 2 * height };
        Assert.Equal(expected, outer.Bounds.Height);
        Assert.Equal(expected, KeptHeightOf(outer));

        around.Children.Add(ControlOf(new Item(height)));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(expected + height, KeptHeightOf(outer));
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

    // Runs the jobs, and gives the largest move on the screen that a part made after one of them. A check runs after each layout, before the next body.
    private static double LargestMoveWhileBodiesCome(ScrollViewer scroller, Visual part)
    {
        var top = TopInView(scroller, part);
        var largest = 0d;
        void Check() => largest = Math.Max(largest, Math.Abs(TopInView(scroller, part) - top));
        void OnLayoutUpdated(object? sender, EventArgs e) => Dispatcher.UIThread.Post(Check, DispatcherPriority.Input);

        scroller.LayoutUpdated += OnLayoutUpdated;
        Dispatcher.UIThread.RunJobs();
        scroller.LayoutUpdated -= OnLayoutUpdated;
        Check();
        return largest;
    }

    // From the content and the offset, so a check does no layout and reads a new offset.
    private static double TopInView(ScrollViewer scroller, Visual part) =>
        part.TranslatePoint(default, (Visual)scroller.Content!)!.Value.Y - scroller.Offset.Y;

    // Places with a line of 20 above each one. The scroll is at the line of the index, 10 below the top of the view, and no body is in.
    private static (Window Window, ScrollViewer Scroller, List<Border> Lines) ShowPlaces(int lineInView, params object[] items)
    {
        var lines = items.Select(_ => new Border { Height = 20 }).ToList();
        var stack = new StackPanel();
        for (var i = 0; i < items.Length; i++)
            stack.Children.AddRange([lines[i], ControlOf(items[i])]);
        var scroller = new ScrollViewer { Content = stack };
        var window = TestWindow.Show(new Panel());
        window.Content = scroller;
        RunFirstFrame();
        scroller.Offset = new Vector(0, lines[lineInView].Bounds.Y - 10);
        RunFirstFrame();
        return (window, scroller, lines);
    }

    private static object[] ItemsOfOneType() => [.. Enumerable.Range(0, 12).Select(number => new Item(40 + number % 4 * 130))];

    private static object[] ItemsOfManyTypes() =>
        [.. Enumerable.Range(0, 12).Select(number => (object)((number % 3) switch { 0 => new Item(40), 1 => new OtherItem(450), _ => new ThirdItem(170) }))];

    private static object[] HighItems() => [.. Enumerable.Range(0, 12).Select(number => new Item(2000 + number * 100))];

    // One high body sets the places, and the bodies after it are far lower.
    private static object[] LowItems() => [.. Enumerable.Range(0, 12).Select(number => new Item(number % 4 == 0 ? 1500 : 20))];

    private static object[] ItemsOf(string kind) => kind switch
    {
        "one type" => ItemsOfOneType(),
        "many types" => ItemsOfManyTypes(),
        "low" => LowItems(),
        _ => HighItems()
    };

    [AvaloniaTheory]
    [InlineData("one type", 4)]
    [InlineData("one type", 9)]
    [InlineData("many types", 4)]
    [InlineData("many types", 9)]
    [InlineData("high", 4)]
    [InlineData("high", 9)]
    [InlineData("low", 4)]
    [InlineData("low", 7)]
    public void Scroll_WhileBodiesCome_KeepsTheLineInViewInItsPlace(string kind, int lineInView)
    {
        var (window, scroller, lines) = ShowPlaces(lineInView, ItemsOf(kind));

        Assert.Equal(0, LargestMoveWhileBodiesCome(scroller, lines[lineInView]));
        AssertOnlyTheBodiesNearTheViewAreMade(scroller);
        window.Close();
    }

    // Each place in view has its body, and a place far from the view has none.
    private static void AssertOnlyTheBodiesNearTheViewAreMade(ScrollViewer scroller)
    {
        var places = ((StackPanel)scroller.Content!).Children.OfType<ContentControlNearView>().ToList();
        var view = new Rect(scroller.Bounds.Size);
        var inView = places.Where(place => view.Intersects(new Rect(new Point(0, TopInView(scroller, place)), place.Bounds.Size))).ToList();
        Assert.NotEmpty(inView);
        Assert.All(inView, place => Assert.NotNull(BodyIn(place)));
        Assert.Contains(places, place => MadeBodyOf(place) is null);
    }

    [AvaloniaFact]
    public void Scroll_OfTheUserBetweenTwoBodies_Stays()
    {
        const double step = 60;
        var (window, scroller, lines) = ShowPlaces(9, ItemsOfOneType());
        RunBodiesInView();
        var top = TopInView(scroller, lines[9]);

        // The jobs of the first body post the scroll, so it comes before the second one.
        var scrolls = 0;
        void OnLayoutUpdated(object? sender, EventArgs e)
        {
            if (scrolls++ == 0)
                Dispatcher.UIThread.Post(() => scroller.Offset += new Vector(0, -step), DispatcherPriority.Input);
        }
        scroller.LayoutUpdated += OnLayoutUpdated;
        Dispatcher.UIThread.RunJobs();
        scroller.LayoutUpdated -= OnLayoutUpdated;

        Assert.True(scrolls > 1);
        Assert.Equal(top + step, TopInView(scroller, lines[9]));
        window.Close();
    }

    [AvaloniaFact]
    public void Scroll_AtTheTopWhileBodiesCome_StaysAtTheTop()
    {
        var (window, scroller, lines) = ShowPlaces(0, ItemsOfManyTypes());
        Assert.Equal(0, scroller.Offset.Y);

        Assert.Equal(0, LargestMoveWhileBodiesCome(scroller, lines[0]));
        Assert.Equal(0, scroller.Offset.Y);
        window.Close();
    }

    [AvaloniaFact]
    public void Scroll_WhileOnlyBodiesBelowTheViewCome_KeepsTheOffset()
    {
        var stack = new StackPanel { Children = { new Border { Height = 1000 }, new Border { Height = 1000 } } };
        stack.Children.AddRange(ItemsOfManyTypes().Select(ControlOf));
        var scroller = new ScrollViewer { Content = stack };
        var window = TestWindow.Show(new Panel());
        window.Content = scroller;
        RunFirstFrame();
        scroller.Offset = new Vector(0, 700);

        Assert.Equal(0, LargestMoveWhileBodiesCome(scroller, stack.Children[1]));
        Assert.Equal(700, scroller.Offset.Y);
        window.Close();
    }

    [AvaloniaFact]
    public void Scroll_InAnAreaThatIsNotShownWhileBodiesCome_GivesNoError()
    {
        var (window, scroller, _) = ShowPlaces(4, ItemsOfOneType());
        var offset = scroller.Offset.Y;

        scroller.IsVisible = false;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(offset, scroller.Offset.Y);
        window.Close();
    }

    // The user opens the card, so its body pushes the cards below it down.
    [AvaloniaFact]
    public void Open_ACardAboveTheView_KeepsTheOffset()
    {
        var bodies = new MadeBodies(["one", "closed", .. Names(20)]);
        bodies.Scroller.Offset = new Vector(0, 400);
        Dispatcher.UIThread.RunJobs();
        var card = CardIn(bodies.List, "name 8");
        var top = TopInView(bodies.Scroller, card);
        var height = CardIn(bodies.List, "closed").Bounds.Height;

        OpenWithNoAnimation(CardIn(bodies.List, "closed"));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(400, bodies.Scroller.Offset.Y);
        var grown = CardIn(bodies.List, "closed").Bounds.Height - height;
        Assert.True(grown >= BodyHeight, $"The card is {grown} higher.");
        Assert.Equal(top + grown, TopInView(bodies.Scroller, card));
        bodies.Window.Close();
    }

    // The places are 300 high and the bodies 40, and the view starts at the line of the last body. No job of the release ran.
    private static (Window Window, ScrollViewer Scroller, List<Border> Lines) ShowTheEndWithLowBodies()
    {
        var (window, scroller, lines) = ShowPlaces(10, [.. Enumerable.Range(0, 12).Select(_ => new Item(40))]);
        var top = TopInView(scroller, lines[10]);
        Dispatcher.UIThread.RunJobs(DispatcherPriority.ContextIdle);
        AssertOnlyTheBodiesNearTheViewAreMade(scroller);
        Assert.Equal(top, TopInView(scroller, lines[10]));
        return (window, scroller, lines);
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(50)]
    public void Scroll_AtTheEndOfAContentThatGetsShort_StaysUntilTheBodiesInViewAreInThenGoesToTheEnd(double minHeight)
    {
        var (window, scroller, _) = ShowTheEndWithLowBodies();
        var content = (StackPanel)scroller.Content!;
        Assert.Equal(scroller.Offset.Y + scroller.Viewport.Height, scroller.Extent.Height);

        // A height that another part sets while this one is held is there after the release.
        content.SetValue(Layoutable.MinHeightProperty, minHeight);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(minHeight, content.MinHeight);
        Assert.Equal(12 * (20 + 40), scroller.Extent.Height);
        Assert.Equal(scroller.Extent.Height - scroller.Viewport.Height, scroller.Offset.Y);
        window.Close();
    }

    [AvaloniaFact]
    public void Detach_AContentThatHoldsItsHeight_ReleasesIt()
    {
        var (window, scroller, _) = ShowTheEndWithLowBodies();
        var content = (StackPanel)scroller.Content!;
        Assert.True(content.IsSet(Layoutable.MinHeightProperty));

        window.Content = null;
        Assert.False(content.IsSet(Layoutable.MinHeightProperty));
        window.Content = scroller;
        Dispatcher.UIThread.RunJobs();

        Assert.False(content.IsSet(Layoutable.MinHeightProperty));
        Assert.Equal(12 * (20 + 40), scroller.Extent.Height);
        window.Close();
    }

    // The content has a larger height of its own, so the scroll has its room already.
    [AvaloniaFact]
    public void Scroll_InAContentWithALargerMinHeight_KeepsThatHeight()
    {
        const double height = 6000;
        var (window, scroller, lines) = ShowPlaces(10, [.. Enumerable.Range(0, 12).Select(_ => new Item(40))]);
        var content = (StackPanel)scroller.Content!;
        content.MinHeight = height;
        var lowest = height;
        void OnLayoutUpdated(object? sender, EventArgs e) => lowest = Math.Min(lowest, content.MinHeight);

        scroller.LayoutUpdated += OnLayoutUpdated;
        Assert.Equal(0, LargestMoveWhileBodiesCome(scroller, lines[10]));
        scroller.LayoutUpdated -= OnLayoutUpdated;

        Assert.Equal(height, lowest);
        Assert.Equal(height, content.MinHeight);
        window.Close();
    }

    // The window is 300 high: near is 30 above and below the view, and a body leaves at 105.
    private const double WindowHeight = 300;

    // Every body is made, and the scroll is at the top.
    private static (Window Window, ScrollViewer Scroller, List<ContentControlNearView> Controls) ShowControls(params ContentControlNearView[] controls)
    {
        var stack = new StackPanel();
        stack.Children.AddRange(controls);
        var scroller = new ScrollViewer { Content = stack };
        var window = TestWindow.Show(scroller, 400, WindowHeight);
        MakeEveryBody(controls);
        Dispatcher.UIThread.RunJobs();
        return (window, scroller, [.. controls]);
    }

    private static void MakeEveryBody(IEnumerable<ContentControlNearView> controls)
    {
        foreach (var control in controls.Where(control => MadeBodyOf(control) is null))
        {
            control.ShowNow();
            MakeEveryBody(ControlsIn(control));
        }
    }

    private static (Window Window, ScrollViewer Scroller, List<ContentControlNearView> Controls) ShowItems(params object[] items) =>
        ShowControls([.. items.Select(ControlOf)]);

    private static ContentControlNearView ControlWith(Control view) => new() { Content = "text", ContentTemplate = new FuncDataTemplate<string>((_, _) => view) };

    private static void ScrollTo(ScrollViewer scroller, double place)
    {
        scroller.Offset = new Vector(0, place);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(place, scroller.Offset.Y);
    }

    // One layout and no job.
    private static void ScrollInOneLayout(ScrollViewer scroller, double place)
    {
        scroller.Offset = new Vector(0, place);
        scroller.UpdateLayout();
    }

    [AvaloniaFact]
    public void Scroll_ABodyOutOfTheView_TakesItOutOfTheWindowAndBringsTheSameOneBack()
    {
        var (window, scroller, controls) = ShowItems(new Item(410), new Item(420), new Item(430), new Item(440));
        var bodies = controls.Select(MadeBodyOf).ToList();
        Assert.All(bodies, Assert.NotNull);

        for (var call = 0; call < 2; call++)
        {
            ScrollTo(scroller, 0);
            Assert.Equal([true, false, false, false], controls.Select(control => BodyIn(control) is not null));
            ScrollTo(scroller, scroller.Extent.Height - scroller.Viewport.Height);
            Assert.Equal([false, false, false, true], controls.Select(control => BodyIn(control) is not null));

            Assert.Equal(bodies, controls.Select(MadeBodyOf));
            Assert.Equal([410, 420, 430, 440], controls.Select(control => control.Bounds.Height));
        }
        window.Close();
    }

    [AvaloniaFact]
    public void Scroll_ByASmallStep_DoesNotTakeABodyOutAndIn()
    {
        var (window, scroller, controls) = ShowItems(new Item(400), new Item(2000));

        foreach (var (place, isIn) in new[] { (500, true), (510, false), (440, false), (425, true), (500, true), (510, false) })
        {
            ScrollTo(scroller, place);
            Assert.True(isIn == BodyIn(controls[0]) is not null, $"At {place} the body is in the window: {!isIn}.");
        }
        window.Close();
    }

    [AvaloniaFact]
    public void Scroll_ToAKeptBody_ShowsItInTheSameLayout()
    {
        var (window, scroller, controls) = ShowItems(new Item(410), new Item(420), new Item(430), new Item(440));
        Assert.True(IsKept(controls[2]));

        ScrollInOneLayout(scroller, 900);

        Assert.Equal(new Rect(0, 0, controls[2].Bounds.Width, 430), BodyIn(controls[2])!.Bounds);
        Assert.Equal(900, scroller.Offset.Y);
        window.Close();
    }

    [AvaloniaFact]
    public void Scroll_OverBodiesOfOtherHeights_NeverMovesTheContent()
    {
        var (window, scroller, controls) = ShowItems(ItemsOfOneType());
        var places = controls.Select(control => control.Bounds).ToList();
        var end = scroller.Extent.Height - scroller.Viewport.Height;
        var changes = 0;
        void OnLayoutUpdated(object? sender, EventArgs e)
        {
            if (!places.SequenceEqual(controls.Select(control => control.Bounds)))
                changes++;
        }

        scroller.LayoutUpdated += OnLayoutUpdated;
        for (var place = 0d; place < end; place += 70)
            ScrollTo(scroller, place);
        for (var place = end; place > 0; place -= 310)
            ScrollTo(scroller, place);
        scroller.LayoutUpdated -= OnLayoutUpdated;

        Assert.Equal(0, changes);
        Assert.Contains(controls, IsKept);
        window.Close();
    }

    // A value changes the height while the body is out. It comes back above the view, so all below it would move.
    [AvaloniaTheory]
    [InlineData(700)]
    [InlineData(150)]
    public void Scroll_ToAKeptBodyWithAnotherHeightAboveTheView_KeepsWhatTheUserSeesInTheSameLayout(double newHeight)
    {
        var (window, scroller, controls) = ShowItems([.. Enumerable.Range(0, 6).Select(_ => new Item(400))]);
        ScrollTo(scroller, 1400);
        Assert.True(IsKept(controls[1]));
        Assert.True(IsKept(controls[0]));
        MadeBodyOf(controls[0])!.Height = newHeight;
        MadeBodyOf(controls[1])!.Height = newHeight;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(400, controls[1].Bounds.Height);
        var top = TopInView(scroller, controls[2]);

        ScrollInOneLayout(scroller, 820);

        Assert.NotNull(BodyIn(controls[1]));
        Assert.Equal(newHeight, controls[1].Bounds.Height);
        Assert.Equal(top + 1400 - 820, TopInView(scroller, controls[2]));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(top + 1400 - 820, TopInView(scroller, controls[2]));
        window.Close();
    }

    [AvaloniaFact]
    public void Scroll_ToAKeptBodyAfterAChangeOfTheWidth_KeepsWhatTheUserSeesInTheSameLayout()
    {
        var (window, scroller, controls) = ShowControls([.. Enumerable.Range(0, 6).Select(_ => ControlWith(new PanelThatWraps(160000)))]);
        ScrollTo(scroller, 1400);
        var height = controls[1].Bounds.Height;
        window.Width = 200;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(height, controls[1].Bounds.Height);

        ScrollInOneLayout(scroller, controls[2].Bounds.Y + 20);

        Assert.True(controls[1].Bounds.Height > 1.5 * height, $"The body is {controls[1].Bounds.Height} high.");
        Assert.Equal(-20, TopInView(scroller, controls[2]));
        window.Close();
    }

    [AvaloniaFact]
    public void ShowNow_ABodyOutOfTheView_IsInTheWindowForOneLayoutThenLeaves()
    {
        var steps = new List<string>();
        var body = NewBody();
        body.AttachedToVisualTree += (_, _) => steps.Add("in");
        body.SizeChanged += (_, _) => steps.Add("layout");
        body.DetachedFromVisualTree += (_, _) => steps.Add("out");

        var (window, _, controls) = ShowControls(ControlOf(new Item(2000)), ControlWith(body));

        Assert.Equal(["in", "layout", "out"], steps);
        Assert.Same(body, MadeBodyOf(controls[1]));
        Assert.Equal(BodyHeight, controls[1].Bounds.Height);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Scroll_ABodyWithBodiesOutOfTheView_LeavesAndComesBackWithThem(bool threeLevels)
    {
        object items = new ItemOfItems(new Item(500), new Item(600), new Item(700));
        if (threeLevels)
            items = new ItemOfAnItem((ItemOfItems)items);
        var (window, scroller, controls) = ShowItems(new Item(3000), items);
        var outer = controls[1];
        Assert.True(IsKept(outer));
        Assert.Equal(1800, outer.Bounds.Height);
        var inner = MadeBodyOf(outer)!.GetLogicalDescendants().OfType<ContentControlNearView>().ToList();
        Assert.Equal(threeLevels ? 4 : 3, inner.Count);
        Assert.All(inner, control => Assert.NotNull(MadeBodyOf(control)));
        var made = inner.Select(MadeBodyOf).ToList();

        for (var call = 0; call < 2; call++)
        {
            ScrollInOneLayout(scroller, 3000);
            Assert.NotNull(BodyIn(outer));
            Assert.NotNull(BodyIn(inner[^3]));
            Dispatcher.UIThread.RunJobs();
            Assert.Null(BodyIn(inner[^1]));
            Assert.Equal(1800, outer.Bounds.Height);
            ScrollTo(scroller, 0);
            Assert.True(IsKept(outer));
        }
        Assert.Equal(made, inner.Select(MadeBodyOf));

        // The outer body leaves also while a body inside it waits.
        ScrollTo(scroller, 3000);
        var waiting = ControlOf(new Item(800));
        ((StackPanel)inner[^1].Parent!).Children.Add(waiting);
        scroller.Offset = default;
        Dispatcher.UIThread.RunJobs();
        Assert.True(IsKept(outer));
        Assert.Null(MadeBodyOf(waiting));
        Assert.Equal(1800 + waiting.Bounds.Height, outer.Bounds.Height);
        window.Close();
    }

    [AvaloniaFact]
    public void Focus_InABodyOutOfTheView_KeepsItInTheWindowUntilTheFocusGoes()
    {
        var box = new TextBox { Height = 400 };
        var other = new Button();
        var (window, scroller, controls) = ShowControls(ControlWith(box), ControlOf(new Item(2000)));
        ((StackPanel)scroller.Content!).Children.Add(other);
        box.Focus();

        ScrollTo(scroller, 1500);
        Assert.True(box.IsFocused);
        Assert.Same(box, BodyIn(controls[0]));

        other.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.True(IsKept(controls[0]));
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Press_ThatStartedInABodyOutOfTheView_KeepsItInTheWindowUntilTheButtonIsUp(bool windowLosesThePointer)
    {
        var body = new Border { Height = 400, Background = Brushes.Gray };
        var (window, scroller, controls) = ShowControls(ControlWith(body), ControlOf(new Item(2000)));
        TestWindow.Render();
        var pointer = PointerInput.WatchPressedPointer(controls[0]);
        window.MouseMove(new Point(50, 50));
        window.MouseDown(new Point(50, 50), MouseButton.Left);

        PointerInput.Wheel(window, new Point(50, 50), new Vector(0, -40), RawInputModifiers.LeftMouseButton);
        Assert.True(scroller.Offset.Y > 510, $"The wheel scrolls to {scroller.Offset.Y}.");
        Assert.Same(body, BodyIn(controls[0]));

        if (windowLosesThePointer)
        {
            pointer()!.Capture(null);
            window.MouseMove(new Point(60, 60));
        }
        else
        {
            window.MouseUp(new Point(50, 50), MouseButton.Left);
        }
        Dispatcher.UIThread.RunJobs();
        Assert.True(IsKept(controls[0]));
        window.Close();
    }

    [AvaloniaFact]
    public void Drag_OfAValueInABodyOutOfTheView_GoesOnUntilTheRelease()
    {
        var value = new NumberValue();
        var drag = new DragValue { DataContext = value, Height = 24, VerticalAlignment = VerticalAlignment.Top };
        drag.Bind(DragValue.ValueProperty, new Avalonia.Data.Binding(nameof(NumberValue.Value)) { Mode = Avalonia.Data.BindingMode.TwoWay });
        var (window, scroller, controls) = ShowControls(ControlWith(new Border { Height = 400, Child = drag }), ControlOf(new Item(2000)));
        TestWindow.Render();
        var at = PointerInput.CenterOf(window, drag);
        window.MouseMove(at);
        window.MouseDown(at, MouseButton.Left);
        window.MouseMove(at + new Vector(20, 0), RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        var before = drag.Value;

        ScrollTo(scroller, 1500);
        window.MouseMove(at + new Vector(60, 0), RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        Assert.NotNull(BodyIn(controls[0]));
        Assert.True(drag.Value > before, $"The drag goes from {before} to {drag.Value}.");

        window.MouseUp(at + new Vector(60, 0), MouseButton.Left);
        window.FocusManager!.ClearFocus();
        Dispatcher.UIThread.RunJobs();
        Assert.True(IsKept(controls[0]));
        window.Close();
    }

    private sealed class RecordingReorder : IReorderTarget
    {
        public bool DragHandleIsPressed { get; set; } = true;
        public List<(int Source, int Insert)> Drops { get; } = [];
        public bool CanDrop(int sourceIndex, int insertIndex) => true;
        public void Dropped(int sourceIndex, int insertIndex) => Drops.Add((sourceIndex, insertIndex));
    }

    [AvaloniaFact]
    public void Drag_OfACardInABodyOutOfTheView_GoesOnUntilTheDrop()
    {
        var reorder = new RecordingReorder();
        var inner = new ListCard
        {
            ReorderTarget = reorder,
            ItemsSource = new[] { "one", "two", "three" },
            ItemTemplate = new FuncDataTemplate<string>((name, _) => new Border { Height = 100, Background = Brushes.Gray, Tag = name })
        };
        var (window, scroller, controls) = ShowControls(ControlWith(inner), ControlOf(new Item(2000)));
        TestWindow.Render();
        window.MouseMove(new Point(50, 50));
        window.MouseDown(new Point(50, 50), MouseButton.Left);
        window.MouseMove(new Point(50, 80), RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        Assert.True(inner.IsDragging);

        ScrollTo(scroller, 1500);
        Assert.Same(inner, BodyIn(controls[0]));
        Assert.True(inner.IsDragging);

        window.MouseUp(new Point(50, 80), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal([(0, 3)], reorder.Drops);
        Assert.True(IsKept(controls[0]));
        window.Close();
    }

    // The popups of a body: a dropdown, the wheel of a color and a context menu.
    private static Control OpenerOf(string kind) => kind switch
    {
        "dropdown" => new ToggleButtonPopup { PopupContent = new Border { Width = 100, Height = 100 } },
        "color" => new SelectorColor { DataContext = new StringValue() },
        _ => new Border { Background = Brushes.Gray, ContextMenu = new ContextMenu { Items = { new MenuItem { Header = "Reset" } } } }
    };

    private static Popup OpenPopupOf(Control opener)
    {
        if (opener.ContextMenu is { } menu)
        {
            ContextMenuInput.Request(opener);
            return (Popup)menu.Parent!;
        }

        var toggle = opener as ToggleButton ?? opener.GetVisualDescendants().OfType<ToggleButton>().First(part => part.Name == "popupToggle");
        toggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        return toggle.GetLogicalDescendants().OfType<Popup>().Single();
    }

    [AvaloniaTheory]
    [InlineData("dropdown")]
    [InlineData("color")]
    [InlineData("menu")]
    public void Scroll_WithAnOpenPopupOfABody_KeepsThemInTheWindowUntilThePopupCloses(string kind)
    {
        var opener = OpenerOf(kind);
        opener.Height = 24;
        opener.VerticalAlignment = VerticalAlignment.Top;
        var (window, scroller, controls) = ShowControls(ControlWith(new Border { Height = 400, Child = opener }), ControlOf(new Item(2000)));
        TestWindow.Render();
        var popup = OpenPopupOf(opener);
        Assert.True(popup.IsOpen);

        for (var i = 0; i < 20; i++)
            PointerInput.Wheel(window, new Point(5, 290), new Vector(0, -1), RawInputModifiers.None);
        // A menu takes the wheel outside it, so only the application can scroll.
        Assert.Equal(kind != "menu", scroller.Offset.Y > 510);
        ScrollTo(scroller, 1500);
        Assert.True(popup.IsOpen);
        Assert.NotNull(BodyIn(controls[0]));

        popup.Close();
        window.FocusManager!.ClearFocus();
        Dispatcher.UIThread.RunJobs();
        Assert.True(IsKept(controls[0]));
        window.Close();
    }

    [AvaloniaFact]
    public void Add_TheSelectedItemOutOfView_ShowsItsBodyInTheSameFrameThenKeepsIt()
    {
        var names = Names(20);
        var bodies = new MadeBodies(names);
        names.Add("new");
        bodies.List.SelectedItem = "new";
        RunFirstFrame();
        var card = CardIn(bodies.List, "new");
        var control = (ContentControlNearView)card.Content!;
        Assert.NotNull(BodyIn(control));
        var height = card.Bounds.Height;

        Dispatcher.UIThread.RunJobs();
        Assert.True(IsKept(control));
        Assert.Equal(BodyHeight, control.Bounds.Height);
        Assert.Equal(height, card.Bounds.Height);

        bodies.Scroller.ScrollToEnd();
        bodies.Scroller.UpdateLayout();
        Assert.NotNull(BodyIn(control));
        Assert.Contains("new", bodies.InView());
        bodies.Window.Close();
    }

    [AvaloniaFact]
    public void Open_AgainACardWithAKeptBody_ShowsTheSameBody()
    {
        var bodies = new MadeBodies(Names(20));
        var card = CardIn(bodies.List, "name 0");
        var control = (ContentControlNearView)card.Content!;
        var body = MadeBodyOf(control);
        var height = card.Bounds.Height;
        foreach (var collapse in card.GetVisualDescendants().OfType<PanelCollapse>())
            collapse.Transitions = null;
        bodies.Scroller.ScrollToEnd();
        Dispatcher.UIThread.RunJobs();
        Assert.True(IsKept(control));

        for (var call = 0; call < 2; call++)
        {
            card.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();
            bodies.Scroller.Offset = default;
            Dispatcher.UIThread.RunJobs();
            card.IsExpanded = true;
            bodies.Scroller.UpdateLayout();

            Assert.Same(body, BodyIn(control));
            Assert.Equal(height, card.Bounds.Height);
        }
        bodies.Window.Close();
    }

    [AvaloniaTheory]
    [InlineData("out of the window")]
    [InlineData("hidden")]
    public void Show_AgainAPanelWithKeptBodies_LosesNoBodyAndHasNoEmptyPlace(string change)
    {
        var (window, scroller, controls) = ShowItems([.. Enumerable.Range(0, 8).Select(_ => new Item(200))]);
        var made = controls.Select(MadeBodyOf).ToList();

        foreach (var place in new[] { 700d, 0 })
        {
            ScrollTo(scroller, place);
            var before = controls.Select(control => BodyIn(control) is not null).ToList();
            if (change == "hidden")
                scroller.IsVisible = false;
            else
                window.Content = null;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(before, controls.Select(control => BodyIn(control) is not null));
            Assert.Equal(made, controls.Select(MadeBodyOf));

            scroller.IsVisible = true;
            window.Content = scroller;
            window.UpdateLayout();
            Assert.Equal(place, scroller.Offset.Y);
            Assert.Equal(before, controls.Select(control => BodyIn(control) is not null));
        }
        window.Close();
    }

    [AvaloniaFact]
    public void Scroll_WhileThePanelIsHidden_ShowsTheBodiesInViewAgainWithNoEmptyPlace()
    {
        var (window, scroller, controls) = ShowItems([.. Enumerable.Range(0, 8).Select(_ => new Item(200))]);

        scroller.IsVisible = false;
        scroller.Offset = new Vector(0, 900);
        Dispatcher.UIThread.RunJobs();
        scroller.IsVisible = true;
        window.UpdateLayout();

        var view = new Rect(scroller.Bounds.Size);
        var inView = controls.Where(control => view.Intersects(new Rect(control.TranslatePoint(default, scroller)!.Value, control.Bounds.Size))).ToList();
        Assert.True(inView.Count >= 2);
        Assert.All(inView, control => Assert.NotNull(BodyIn(control)));
        window.Close();
    }

    [AvaloniaFact]
    public void Content_AnotherWhileTheBodyIsKept_DropsItAndShowsTheNewOne()
    {
        var (window, scroller, controls) = ShowItems(new Item(2000), new Item(500));
        var old = MadeBodyOf(controls[1])!;
        Assert.True(IsKept(controls[1]));

        controls[1].Content = new Item(600);
        Dispatcher.UIThread.RunJobs();
        Assert.Null(old.Parent);
        Assert.Null(old.DataContext);
        Assert.Null(MadeBodyOf(controls[1]));
        Assert.Equal(500, controls[1].Bounds.Height);
        ScrollTo(scroller, 1700);
        Assert.NotNull(BodyIn(controls[1]));
        Assert.Equal(600, controls[1].Bounds.Height);

        controls[1].Content = null;
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(controls[1].GetLogicalChildren());
        Assert.Equal(0, controls[1].Bounds.Height);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Remove_AnItemWhileItsBodyIsKept_LetsGoOfTheBody(bool becauseOfNewContent)
    {
        var (window, scroller, controls) = ShowItems(new Item(2000), new Item(500));
        var kept = RemoveKept((StackPanel)scroller.Content!, controls, becauseOfNewContent);

        Dispatcher.UIThread.RunJobs();
        ScrollTo(scroller, 1700);

        TestWindow.AssertCollected(kept, "The kept body is still in memory.");
        window.Close();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference RemoveKept(StackPanel stack, List<ContentControlNearView> controls, bool becauseOfNewContent)
    {
        Assert.True(IsKept(controls[1]));
        var kept = new WeakReference(MadeBodyOf(controls[1]));
        if (becauseOfNewContent)
            controls[1].Content = new Item(600);
        else
            stack.Children.Remove(controls[1]);
        controls.Clear();
        return kept;
    }
}
