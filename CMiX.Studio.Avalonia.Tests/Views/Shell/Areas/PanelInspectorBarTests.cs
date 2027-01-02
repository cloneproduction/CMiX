// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Performance;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Positioning;
using CMiX.UI.Themes;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Areas;

// While the user drags the bar of the inspector fast, no new card is made. The cards come when the drag is slow, still or released.
// A pump runs a timer that is due, so the moves of a fast drag draw no frame: two of them are less than the 50 ms of a still bar apart.
public class PanelInspectorBarTests : IDisposable
{
    private const int Filters = 20;

    // In milliseconds. The bar reads no move in less than 4.
    private const int FastPause = 6;

    private const int Tries = 5;

    // Less than the 50 ms of a still bar, so the stall is known before the cards come.
    private static readonly TimeSpan Stall = TimeSpan.FromMilliseconds(40);

    private readonly TestWindows windows = new();
    private readonly DispatcherTimer stallTimer = new(DispatcherPriority.Normal) { Interval = Stall };
    private readonly Stopwatch sinceMove = new();
    private PanelInspectorScreen screen = null!;
    private ScrollViewer dragged = null!;
    private List<Card> cardsBefore = [];
    private Point pointer;
    private bool hasStalled;
    private bool hasNewCard;

    public PanelInspectorBarTests() => stallTimer.Tick += (_, _) => NoteStall();

    public void Dispose()
    {
        stallTimer.Stop();
        windows.Dispose();
    }

    // A stall of the machine makes a fast drag slow or still, and then the cards come. Such a drag proves nothing, so a new screen gets a new drag.
    // The checks of a test come after this call, so a check never runs again.
    private ScrollViewer DragOnANewScreen(Func<ScrollViewer> show, Action<ScrollViewer> drag)
    {
        for (var i = 0; i < Tries; i++)
        {
            windows.Dispose();
            var scroller = show();
            cardsBefore = Cards(scroller);
            hasStalled = false;
            hasNewCard = false;
            drag(scroller);
            stallTimer.Stop();
            if (!hasStalled)
                return scroller;
        }

        throw new InvalidOperationException($"The machine was too slow: each of {Tries} drags had a stall.");
    }

    // A new card takes longer than a stall. When it comes first, it is a fault of CMiX and no stall.
    private void NoteStall()
    {
        NoteNewCard();
        if (!hasNewCard)
            hasStalled = true;
    }

    private void NoteNewCard() => hasNewCard |= Cards(dragged).Except(cardsBefore).Any();

    private void PumpTheDrag()
    {
        TestServiceProviderFactory.Pump();
        NoteNewCard();
    }

    // The timer finds a stall in a pump. The time since the last move finds a stall between two pumps.
    private void StartMove(TimeSpan longest)
    {
        if (sinceMove.Elapsed > longest)
            NoteStall();
        sinceMove.Restart();
        stallTimer.Stop();
        stallTimer.Start();
    }

    private ScrollViewer ShowFilters()
    {
        screen = PanelInspectorScreen.Show(windows);
        AddFilters(screen.Layer);
        screen.Window.Height = 700;
        screen.Select(screen.LayerNode);
        return screen.Scroller;
    }

    // One pixel of the screen is less than a pixel of the layout, and the bar moves the view by less than 0.05 view heights for it.
    private ScrollViewer ShowFiltersAtALargeScale()
    {
        ShowFilters();
        TestWindows.SetScale(screen.Window, 1.5);
        TestServiceProviderFactory.Pump();
        return screen.Scroller;
    }

    private static void AddFilters(Layer layer)
    {
        for (var i = 0; i < Filters; i++)
            layer.TextureModifierManager.Edits.AddItem(typeof(Wave));
        TestServiceProviderFactory.Pump();
    }

    private static Window WindowOf(ScrollViewer scroller) => (Window)TopLevel.GetTopLevel(scroller)!;

    private static Track TrackOf(ScrollViewer scroller) =>
        scroller.GetVisualDescendants().OfType<ScrollBar>()
            .Single(bar => bar.Orientation == Orientation.Vertical && bar.TemplatedParent == scroller)
            .GetVisualDescendants().OfType<Track>().Single();

    private static Point MiddleOf(Visual part) =>
        part.TranslatePoint(new Point(part.Bounds.Width / 2, part.Bounds.Height / 2), (Visual)part.GetVisualRoot()!)!.Value;

    private void PressTheThumb(ScrollViewer scroller)
    {
        stallTimer.Stop();
        dragged = scroller;
        pointer = MiddleOf(TrackOf(scroller).Thumb!);
        WindowOf(scroller).MouseMove(pointer);
        WindowOf(scroller).MouseDown(pointer, MouseButton.Left);
        sinceMove.Restart();
    }

    // Thread.Sleep can take 15 ms longer.
    private static void Wait(int milliseconds)
    {
        var watch = Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < milliseconds)
            Thread.SpinWait(100);
    }

    private void MoveThePressedBar(ScrollViewer scroller, Vector move)
    {
        StartMove(Stall);
        pointer += move;
        new MeasuredInput(WindowOf(scroller)).Drag(pointer);
        PumpTheDrag();
    }

    private static double PixelsPerView(ScrollViewer scroller)
    {
        var track = TrackOf(scroller);
        return scroller.Viewport.Height / (scroller.Extent.Height - scroller.Viewport.Height) * (track.Bounds.Height - track.Thumb!.Bounds.Height);
    }

    private void DragTheThumb(ScrollViewer scroller, int steps, double viewsPerStep, int pause)
    {
        var before = scroller.Offset.Y;
        var pixelsPerView = PixelsPerView(scroller);
        for (var i = 0; i < steps; i++)
        {
            Wait(pause);
            MoveThePressedBar(scroller, new Vector(0, viewsPerStep * pixelsPerView));
        }

        // The cards that come after a stall move the view too.
        var views = (scroller.Offset.Y - before) / scroller.Viewport.Height;
        Assert.True(hasStalled || views / viewsPerStep > steps / 2.0, $"The drag moved the view by {views} view heights.");
    }

    // A step has to take longer than 300 ms to be slow.
    private void PressAndDragFast(ScrollViewer scroller)
    {
        PressTheThumb(scroller);
        DragTheThumb(scroller, steps: 4, viewsPerStep: 1, pause: FastPause);
    }

    // Each move is one pixel of the screen. Most of them run only a layout, so the drag is fast. The pumps keep the jobs of one pump short.
    private void PressAndDragFastInSmallMoves(ScrollViewer scroller)
    {
        const double step = 1 / 1.5;
        var views = step / PixelsPerView(scroller);
        Assert.True(views < 0.05);
        var longest = TimeSpan.FromSeconds(views / 3);
        PressTheThumb(scroller);
        var input = new MeasuredInput(WindowOf(scroller));
        for (var i = 1; i <= 100; i++)
        {
            Wait(1);
            StartMove(longest);
            pointer += new Vector(0, step);
            input.Drag(pointer);
            scroller.UpdateLayout();
            if (i % 10 == 0)
                PumpTheDrag();
        }
    }

    // Faster than a drag that is fast.
    private static void ScrollFarByCode(ScrollViewer scroller)
    {
        var before = scroller.Offset.Y;
        var cards = Cards(scroller).Count;
        for (var i = 0; i < 2; i++)
        {
            Wait(FastPause);
            scroller.Offset += new Vector(0, 2 * scroller.Viewport.Height);
        }
        Assert.Equal(before + 4 * scroller.Viewport.Height, scroller.Offset.Y);
        TestServiceProviderFactory.Pump();
        Assert.True(Cards(scroller).Count > cards);
    }

    private static List<ContentControlNearView> PlacesNearTheView(ScrollViewer scroller) => CardPlaces.PlacesNearTheView(WindowOf(scroller), scroller);

    private static bool IsEveryCardNearTheViewIn(ScrollViewer scroller) =>
        PlacesNearTheView(scroller) is { Count: > 0 } places && places.All(place => CardPlaces.CardInTheWindow(place) is not null);

    private static async Task<bool> WaitForTheCards(ScrollViewer scroller)
    {
        var watch = Stopwatch.StartNew();
        while (!IsEveryCardNearTheViewIn(scroller) && watch.ElapsedMilliseconds < 20000)
            await Task.Delay(5);
        return IsEveryCardNearTheViewIn(scroller);
    }

    private static List<Card> Cards(ScrollViewer scroller) => CardPlaces.CardsIn(scroller);

    [AvaloniaFact]
    public void Drag_TheBarFast_MakesNoCard()
    {
        var scroller = DragOnANewScreen(ShowFilters, PressAndDragFast);
        var frame = InkFrame.CaptureWithNoTimer(WindowOf(scroller));

        Assert.Equal(cardsBefore, Cards(scroller));
        Assert.All(PlacesNearTheView(scroller), place => Assert.Null(place.Card));
        var places = PlacesWithTheirHeaderInView(scroller);
        Assert.NotEmpty(places);
        Assert.All(places, place => Assert.True(ShowsATitle(frame, place)));
    }

    [AvaloniaFact]
    public void Drag_TheBarFastInSmallMoves_MakesNoCard()
    {
        var scroller = DragOnANewScreen(ShowFiltersAtALargeScale, PressAndDragFastInSmallMoves);

        Assert.Equal(cardsBefore, Cards(scroller));
        Assert.All(PlacesNearTheView(scroller), place => Assert.Null(place.Card));
    }

    [AvaloniaFact]
    public async Task Drag_TheBarFastInSmallMovesThenRest_ShowsTheCards()
    {
        var scroller = DragOnANewScreen(ShowFiltersAtALargeScale, PressAndDragFastInSmallMoves);
        Assert.False(IsEveryCardNearTheViewIn(scroller));

        Assert.True(await WaitForTheCards(scroller));
    }

    [AvaloniaFact]
    public void Drag_TheBarFastThenToTheSide_MakesNoCard()
    {
        var scroller = DragOnANewScreen(ShowFilters, scroller =>
        {
            PressAndDragFast(scroller);
            Wait(FastPause);
            MoveThePressedBar(scroller, new Vector(5, 0));
        });

        Assert.Equal(cardsBefore, Cards(scroller));
    }

    // A card that comes back moves the scroll by a small distance.
    [AvaloniaFact]
    public void Drag_TheBarFastWhileCodeScrollsALittle_MakesNoCard()
    {
        var scroller = DragOnANewScreen(ShowFilters, scroller =>
        {
            PressAndDragFast(scroller);
            Wait(FastPause);
            scroller.Offset += new Vector(0, 1);
            TestServiceProviderFactory.Pump();
        });

        Assert.Equal(cardsBefore, Cards(scroller));
    }

    [AvaloniaFact]
    public async Task Drag_TheBarFastThenRest_ShowsTheCardsWithTheButtonDown()
    {
        var scroller = DragOnANewScreen(ShowFilters, PressAndDragFast);
        Assert.False(IsEveryCardNearTheViewIn(scroller));

        Assert.True(await WaitForTheCards(scroller));
    }

    private void ReleaseTheThumb(ScrollViewer scroller)
    {
        new MeasuredInput(WindowOf(scroller)).Release(pointer);
        TestServiceProviderFactory.Pump();
    }

    private ScrollViewer ShowFiltersAfterAFastDrag()
    {
        var scroller = ShowFilters();
        PressAndDragFast(scroller);
        ReleaseTheThumb(scroller);
        return scroller;
    }

    [AvaloniaFact]
    public void Release_AfterAFastDrag_ShowsEveryCardNearTheView()
    {
        foreach (var show in new[] { ShowFilters, ShowFiltersAfterAFastDrag })
        {
            var scroller = DragOnANewScreen(show, PressAndDragFast);
            Assert.False(IsEveryCardNearTheViewIn(scroller));

            ReleaseTheThumb(scroller);

            Assert.True(IsEveryCardNearTheViewIn(scroller));
        }
    }

    [AvaloniaFact]
    public void Drag_TheBarSlowly_ShowsTheCards()
    {
        var scroller = ShowFilters();
        var cards = Cards(scroller).Count;

        PressTheThumb(scroller);
        DragTheThumb(scroller, steps: 25, viewsPerStep: 0.08, pause: 30);

        Assert.True(Cards(scroller).Count > cards);
        Assert.True(IsEveryCardNearTheViewIn(scroller));
    }

    // A SliderCMiX moves its value itself and its thumb raises no event, so the test raises the events of a slider that drags its thumb.
    [AvaloniaFact]
    public void Drag_ASliderInACard_NeverWaits()
    {
        var scroller = ShowFilters();
        var slider = Cards(scroller)[0].GetVisualDescendants().OfType<SliderCMiX>().First();
        var thumb = slider.GetVisualDescendants().OfType<Thumb>().Single();
        WindowOf(scroller).MouseMove(MiddleOf(slider));
        WindowOf(scroller).MouseDown(MiddleOf(slider), MouseButton.Left);
        thumb.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragStartedEvent });

        Wait(FastPause);
        scroller.Offset += new Vector(0, 2 * scroller.Viewport.Height);
        thumb.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = new Vector(20, 2) });
        ScrollFarByCode(scroller);

        Assert.True(IsEveryCardNearTheViewIn(scroller));
    }

    private TreeNode OtherLayerNode => screen.CompositionNode.Children.Single(node => node != screen.LayerNode);

    private ScrollViewer ShowTwoLayersWithFilters()
    {
        ShowFilters();
        ((Composition)screen.CompositionNode.Item!).LayerManager.Edits.AddItem(typeof(Layer));
        AddFilters((Layer)OtherLayerNode.Item!);
        screen.Select(screen.LayerNode);
        return screen.Scroller;
    }

    [AvaloniaFact]
    public async Task Inspect_AnotherItemInAFastDrag_ShowsItsCards()
    {
        DragOnANewScreen(ShowTwoLayersWithFilters, scroller =>
        {
            PressAndDragFast(scroller);
            screen.Select(OtherLayerNode);
        });
        var other = OtherLayerNode;
        Assert.All(PlacesNearTheView(screen.Scroller), place => Assert.Null(place.Card));

        Assert.True(await WaitForTheCards(screen.Scroller));
        Assert.Subset(((Layer)other.Item!).TextureModifierManager.ManagerData.Items.ToHashSet<object?>(), PlacesNearTheView(screen.Scroller).Select(place => place.Content).ToHashSet());
    }

    // The place has no card, so only a listener can keep it. Its item stays in the undo history.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference RemoveTheLastFilter(Layer layer, ScrollViewer scroller)
    {
        var place = CardPlaces.PlacesIn(scroller)[^1];
        Assert.Null(place.Card);
        layer.TextureModifierManager.Edits.RemoveItem((IControl)place.Content!);
        TestServiceProviderFactory.Pump();
        Assert.Equal(Filters - 1, CardPlaces.PlacesIn(scroller).Count);
        return new WeakReference(place);
    }

    private ScrollViewer ShowFiltersInAWindowOfTheInspector()
    {
        ShowFilters();
        var inspector = new PanelInspector { DataContext = screen.Tree.Inspector };
        var window = windows.Add(new Window { Content = inspector, Width = 400, Height = 700 });
        window.Show();
        TestServiceProviderFactory.Pump();
        return inspector.FindControl<ScrollViewer>("scroller")!;
    }

    [AvaloniaFact]
    public void Detach_InAFastDrag_StopsListening()
    {
        var scroller = DragOnANewScreen(ShowFiltersInAWindowOfTheInspector, PressAndDragFast);
        var window = WindowOf(scroller);
        var inspector = window.Content;

        // A card keeps the drawing of the places around it.
        cardsBefore.Clear();
        window.Content = null;
        window.MouseUp(pointer, MouseButton.Left);
        var place = RemoveTheLastFilter(screen.Layer, scroller);
        window.Content = inspector;
        scroller.Offset = default;
        // The renderer holds a part that is gone until it has drawn the frames that wait.
        for (var i = 0; i < 5 && place.IsAlive; i++)
        {
            TestServiceProviderFactory.Pump();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            GarbageCollection.Collect();
        }
        Assert.False(place.IsAlive);

        ScrollFarByCode(scroller);
        Assert.True(IsEveryCardNearTheViewIn(scroller));
    }

    private static double Token(string key) => (double)Application.Current!.FindResource(key)!;

    private static int HeaderHeight => (int)Token("ControlHeightMD");

    private static PixelPoint OriginOf(Visual part) => PixelPoint.FromPoint(part.TranslatePoint(default, (Visual)part.GetVisualRoot()!)!.Value, 1);

    private static List<ContentControlNearView> PlacesWithTheirHeaderInView(ScrollViewer scroller) =>
        PlacesNearTheView(scroller).Where(place => place.TranslatePoint(default, scroller)!.Value.Y is var top && top >= 0 && top + HeaderHeight <= scroller.Viewport.Height).ToList();

    private static ContentControlNearView PlaceOf(ScrollViewer scroller, object item) => CardPlaces.PlacesIn(scroller).Single(place => place.Content == item);

    private static Wave SecondFilter(PanelInspectorScreen screen) => (Wave)screen.Layer.TextureModifierManager.ManagerData.Items[1];

    private static object AddTwoModulators(IModulatable item)
    {
        item.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        item.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        TestServiceProviderFactory.Pump();
        return item.ModulatorManager.ManagerData.Items[0];
    }

    // CardsOut drops a card in the same way. The place stays in view and makes no card until the view moves.
    private static ContentControlNearView DropTheCardOf(ScrollViewer scroller, object item)
    {
        var place = PlaceOf(scroller, item);
        place.BringIntoView();
        TestServiceProviderFactory.Pump();
        Assert.Contains(place, PlacesWithTheirHeaderInView(scroller));
        place.DropCard();
        place.InvalidateMeasure();
        TestServiceProviderFactory.Pump();
        Assert.Null(place.Card);
        return place;
    }

    private static int Difference(InkFrame one, PixelPoint a, InkFrame other, PixelPoint b) =>
        Enumerable.Range(0, 3).Max(channel => Math.Abs(one.Channel(a.X, a.Y, channel) - other.Channel(b.X, b.Y, channel)));

    private static bool ShowsATitle(InkFrame frame, ContentControlNearView place)
    {
        var origin = OriginOf(place);
        var row = new PixelPoint(origin.X, origin.Y + HeaderHeight / 2);
        return Enumerable.Range(2, (int)place.Bounds.Width - 4).Any(x => Difference(frame, row + new PixelVector(x, 0), frame, row + new PixelVector(2, 0)) > 60);
    }

    // The area with the color of the pixel at 2, 2 of the place.
    private static PixelRect BandOf(InkFrame frame, ContentControlNearView place)
    {
        var inside = OriginOf(place) + new PixelVector(2, 2);
        return new PixelRect(inside - new PixelVector(Count(-1, 0), Count(0, -1)), inside + new PixelVector(Count(1, 0) + 1, Count(0, 1) + 1));

        int Count(int x, int y) => Enumerable.Range(1, 1000).TakeWhile(i => Difference(frame, inside + new PixelVector(x * i, y * i), frame, inside) == 0).Count();
    }

    // Shows the card and compares its name, in the color of the title and with no shadow, with the title in the frame.
    private static void AssertTitleIsTheNameOfTheCard(InkFrame titles, ContentControlNearView place)
    {
        var origin = OriginOf(place);
        place.ShowNow();
        var card = place.Card!;
        Assert.False(card.IsSelected);
        var name = card.GetVisualDescendants().OfType<TextBlockShadowed>().First(block => block.Name == "textDisplay");
        name.Foreground = (IBrush)Application.Current!.FindResource("TextMutedBrush")!;
        TextShadow.SetBrush(name, null);
        var cards = InkFrame.Capture(WindowOf(place.FindAncestorOfType<ScrollViewer>()!));
        Assert.Equal(origin, OriginOf(place));

        var box = name.FindAncestorOfType<TextBoxEditable>()!;
        var area = new PixelRect(OriginOf(box), new PixelSize((int)box.Bounds.Width, HeaderHeight - 2));
        Assert.True(cards.Channel(area.X, origin.Y + 2, 0) == titles.Channel(area.X, origin.Y + 2, 0), "The bands have two colors.");
        Assert.Null(titles.InkIn(cards, area.WithY(origin.Y + 1)));
        Assert.True(ShowsATitle(titles, place));

        var header = ((Visual)card.HeaderToggle!).GetVisualDescendants().OfType<BorderPositioned>().First(border => border.Name == "mainBorder");
        Assert.Equal(new PixelRect(OriginOf(header), PixelSize.FromSize(header.Bounds.Size, 1)), BandOf(titles, place));
    }

    [AvaloniaTheory]
    [InlineData("Filter", true)]
    [InlineData("Filter", false)]
    [InlineData("Modulator", true)]
    [InlineData("Modulator", false)]
    public void Title_OfAPlaceWithNoCard_IsWhereTheCardHasItsName(string kind, bool isOpen)
    {
        ShowFilters();
        object item = SecondFilter(screen);
        if (kind == "Modulator")
            item = AddTwoModulators(SecondFilter(screen));
        CardPlaces.MakeEveryOne(PlaceOf(screen.Scroller, SecondFilter(screen)));
        var place = PlaceOf(screen.Scroller, item);
        place.Card!.IsExpanded = isOpen;
        AnimationFrames.RunUntil(() => place.Bounds.Height > HeaderHeight == isOpen);

        DropTheCardOf(screen.Scroller, item);

        Assert.Equal(isOpen, place.Bounds.Height > HeaderHeight);
        AssertTitleIsTheNameOfTheCard(InkFrame.Capture(screen.Window), place);
    }

    [AvaloniaFact]
    public void Rename_AnItemWithNoCard_ShowsTheNewName()
    {
        ShowFilters();
        var place = DropTheCardOf(screen.Scroller, SecondFilter(screen));
        InkFrame.Capture(screen.Window);

        SecondFilter(screen).Name.Value = "Sky";
        var frame = InkFrame.Capture(screen.Window);

        Assert.Null(place.Card);
        Assert.Equal("Sky", CardTitle.GetText(place));
        AssertTitleIsTheNameOfTheCard(frame, place);
    }

    private static void ApplyTheme(string band, string title) =>
        ThemeColors.Apply(Application.Current!.Resources, [KeyValuePair.Create("EntryRestBand", band), KeyValuePair.Create("TextMuted", title)]);

    // The Studio applies the colors of the user at its start. Those brushes do not follow a later change.
    [AvaloniaFact]
    public void Title_TheColorsOfTheThemeChange_IsDrawnAgain()
    {
        var resources = Application.Current!.Resources;
        var keys = resources.Keys.ToList();
        try
        {
            ApplyTheme(band: "#FF400040", title: "#FF00FF00");
            ShowFilters();
            var place = DropTheCardOf(screen.Scroller, SecondFilter(screen));
            Assert.Equal((0, 255), GreenOf(place));

            ApplyTheme(band: "#FF008000", title: "#FFFF00FF");

            Assert.Equal((128, 0), GreenOf(place));
        }
        finally
        {
            foreach (var key in resources.Keys.Except(keys).ToList())
                resources.Remove(key);
        }
    }

    // The green of the band, and of the title where it is the farthest from the band.
    private static (int Band, int Title) GreenOf(ContentControlNearView place)
    {
        var frame = InkFrame.Capture((Window)place.GetVisualRoot()!);
        var row = OriginOf(place) + new PixelVector(0, HeaderHeight / 2);
        var band = frame.Channel(row.X + 2, row.Y, 1);
        return (band, Enumerable.Range(2, (int)place.Bounds.Width - 4).Select(x => frame.Channel(row.X + x, row.Y, 1)).MaxBy(green => Math.Abs(green - band)));
    }

    [AvaloniaFact]
    public void Title_TooLongForThePlace_IsCutAsOnTheCard()
    {
        ShowFilters();
        SecondFilter(screen).Name.Value = new string('W', 100);
        var place = DropTheCardOf(screen.Scroller, SecondFilter(screen));

        AssertTitleIsTheNameOfTheCard(InkFrame.Capture(screen.Window), place);
    }

    [AvaloniaTheory]
    [InlineData(80)]
    [InlineData(47)]
    [InlineData(20)]
    public void Title_InANarrowPlace_StaysInThePlace(double width)
    {
        ShowFilters();
        SecondFilter(screen).Name.Value = string.Concat(Enumerable.Repeat("Long name ", 30));
        PlaceOf(screen.Scroller, SecondFilter(screen)).Width = width;
        TestServiceProviderFactory.Pump();
        var place = DropTheCardOf(screen.Scroller, SecondFilter(screen));
        var titles = InkFrame.Capture(screen.Window);
        var band = new PixelRect(OriginOf(place), new PixelSize((int)width, HeaderHeight));

        CardTitle.SetText(place, null);
        var empty = InkFrame.Capture(screen.Window);

        Assert.Null(place.Card);
        Assert.Equal(band, titles.InkIn(empty, new PixelRect(PixelSize.FromSize(screen.Window.ClientSize, 1))));
    }

    [AvaloniaFact]
    public void Title_TheCardComesAfterAFastDrag_IsNotUnderTheCard()
    {
        var scroller = DragOnANewScreen(ShowFilters, PressAndDragFast);
        var window = WindowOf(scroller);
        var titles = InkFrame.CaptureWithNoTimer(window);
        Assert.All(PlacesWithTheirHeaderInView(scroller), place => Assert.True(ShowsATitle(titles, place)));

        ReleaseTheThumb(scroller);
        Assert.True(IsEveryCardNearTheViewIn(scroller));
        var cards = InkFrame.Capture(window);
        foreach (var place in CardPlaces.PlacesIn(scroller))
            CardTitle.SetText(place, null);

        Assert.Null(cards.InkIn(InkFrame.Capture(window), new PixelRect(PixelSize.FromSize(window.ClientSize, 1))));
    }

    // The drag goes down and back up. The first card leaves the window and then goes, as when too many cards are out.
    [AvaloniaFact]
    public void Title_TheCardLeftAPlaceOfTheSameSize_ShowsAgain()
    {
        Size size = default;
        var scroller = DragOnANewScreen(ShowFilters, scroller =>
        {
            var place = CardPlaces.PlacesIn(scroller)[0];
            size = place.Bounds.Size;
            InkFrame.Capture(WindowOf(scroller));
            PressAndDragFast(scroller);
            Assert.NotNull(place.Card);
            Assert.False(place.IsCardInTheWindow);
            place.DropCard();
            DragTheThumb(scroller, steps: 4, viewsPerStep: -1, pause: FastPause);
        });
        var place = CardPlaces.PlacesIn(scroller)[0];
        var frame = InkFrame.CaptureWithNoTimer(WindowOf(scroller));

        Assert.Null(place.Card);
        Assert.Equal(size, place.Bounds.Size);
        Assert.Contains(place, PlacesWithTheirHeaderInView(scroller));
        Assert.True(ShowsATitle(frame, place));
    }
}
