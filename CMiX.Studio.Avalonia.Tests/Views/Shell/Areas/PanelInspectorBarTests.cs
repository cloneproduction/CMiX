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
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Performance;
using CMiX.Studio.Avalonia.Tests.Support;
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

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private PanelInspectorScreen ShowFilters()
    {
        var screen = PanelInspectorScreen.Show(windows);
        AddFilters(screen.Layer);
        screen.Window.Height = 700;
        screen.Select(screen.LayerNode);
        return screen;
    }

    // One pixel of the screen is less than a pixel of the layout, and the bar moves the view by less than 0.05 view heights for it.
    private ScrollViewer ShowFiltersAtALargeScale()
    {
        var screen = ShowFilters();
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

    private static Point PressTheThumb(ScrollViewer scroller)
    {
        var point = MiddleOf(TrackOf(scroller).Thumb!);
        WindowOf(scroller).MouseMove(point);
        WindowOf(scroller).MouseDown(point, MouseButton.Left);
        return point;
    }

    // Thread.Sleep can take 15 ms longer.
    private static void Wait(int milliseconds)
    {
        var watch = Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < milliseconds)
            Thread.SpinWait(100);
    }

    private static void MoveThePressedBar(ScrollViewer scroller, Point point)
    {
        new MeasuredInput(WindowOf(scroller)).Drag(point);
        TestServiceProviderFactory.Pump();
    }

    private static double PixelsPerView(ScrollViewer scroller)
    {
        var track = TrackOf(scroller);
        return scroller.Viewport.Height / (scroller.Extent.Height - scroller.Viewport.Height) * (track.Bounds.Height - track.Thumb!.Bounds.Height);
    }

    // Moves the pressed bar. Gives the last point of the pointer.
    private static Point DragTheThumb(ScrollViewer scroller, Point point, int steps, double viewsPerStep, int pause)
    {
        var before = scroller.Offset.Y;
        var pixelsPerView = PixelsPerView(scroller);
        for (var i = 0; i < steps; i++)
        {
            Wait(pause);
            point += new Point(0, viewsPerStep * pixelsPerView);
            MoveThePressedBar(scroller, point);
        }

        var views = (scroller.Offset.Y - before) / scroller.Viewport.Height;
        Assert.True(views / viewsPerStep > steps / 2.0, $"The drag moved the view by {views} view heights.");
        return point;
    }

    // A step has to take longer than 300 ms to be slow.
    private static Point PressAndDragFast(ScrollViewer scroller) => DragTheThumb(scroller, PressTheThumb(scroller), steps: 4, viewsPerStep: 1, pause: FastPause);

    // Each move is one pixel of the screen. Most of them run only a layout, so the drag is fast. The pumps keep the jobs of one pump short.
    private static void PressAndDragFastInSmallMoves(ScrollViewer scroller)
    {
        const int steps = 100;
        const double step = 1 / 1.5;
        Assert.True(step / PixelsPerView(scroller) < 0.05);
        var before = scroller.Offset.Y;
        var point = PressTheThumb(scroller);
        var input = new MeasuredInput(WindowOf(scroller));
        var watch = Stopwatch.StartNew();
        for (var i = 1; i <= steps; i++)
        {
            Wait(1);
            input.Drag(point + new Point(0, i * step));
            scroller.UpdateLayout();
            if (i % 10 == 0)
                TestServiceProviderFactory.Pump();
        }

        var speed = (scroller.Offset.Y - before) / scroller.Viewport.Height / watch.Elapsed.TotalSeconds;
        Assert.True(speed > 3, $"The drag has a speed of {speed} view heights per second.");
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
        while (!IsEveryCardNearTheViewIn(scroller) && watch.ElapsedMilliseconds < 2000)
            await Task.Delay(5);
        return IsEveryCardNearTheViewIn(scroller);
    }

    private static List<Card> Cards(ScrollViewer scroller) => CardPlaces.CardsIn(scroller);

    [AvaloniaFact]
    public void Drag_TheBarFast_MakesNoCard()
    {
        var scroller = ShowFilters().Scroller;
        var cards = Cards(scroller);

        PressAndDragFast(scroller);
        var frame = InkFrame.CaptureWithNoTimer(WindowOf(scroller));

        Assert.Equal(cards, Cards(scroller));
        Assert.All(PlacesNearTheView(scroller), place => Assert.Null(place.Card));
        var places = PlacesWithTheirHeaderInView(scroller);
        Assert.NotEmpty(places);
        Assert.All(places, place => Assert.True(ShowsATitle(frame, place)));
    }

    [AvaloniaFact]
    public void Drag_TheBarFastInSmallMoves_MakesNoCard()
    {
        var scroller = ShowFiltersAtALargeScale();
        var cards = Cards(scroller);

        PressAndDragFastInSmallMoves(scroller);

        Assert.Equal(cards, Cards(scroller));
        Assert.All(PlacesNearTheView(scroller), place => Assert.Null(place.Card));
    }

    [AvaloniaFact]
    public async Task Drag_TheBarFastInSmallMovesThenRest_ShowsTheCards()
    {
        var scroller = ShowFiltersAtALargeScale();

        PressAndDragFastInSmallMoves(scroller);
        Assert.False(IsEveryCardNearTheViewIn(scroller));

        Assert.True(await WaitForTheCards(scroller));
    }

    [AvaloniaFact]
    public void Drag_TheBarFastThenToTheSide_MakesNoCard()
    {
        var scroller = ShowFilters().Scroller;
        var cards = Cards(scroller);

        var point = PressAndDragFast(scroller);
        Wait(FastPause);
        MoveThePressedBar(scroller, point + new Point(5, 0));

        Assert.Equal(cards, Cards(scroller));
    }

    // A card that comes back moves the scroll by a small distance.
    [AvaloniaFact]
    public void Drag_TheBarFastWhileCodeScrollsALittle_MakesNoCard()
    {
        var scroller = ShowFilters().Scroller;
        var cards = Cards(scroller);

        PressAndDragFast(scroller);
        Wait(FastPause);
        scroller.Offset += new Vector(0, 1);
        TestServiceProviderFactory.Pump();

        Assert.Equal(cards, Cards(scroller));
    }

    [AvaloniaFact]
    public async Task Drag_TheBarFastThenRest_ShowsTheCardsWithTheButtonDown()
    {
        var scroller = ShowFilters().Scroller;

        PressAndDragFast(scroller);
        Assert.False(IsEveryCardNearTheViewIn(scroller));

        Assert.True(await WaitForTheCards(scroller));
    }

    [AvaloniaFact]
    public void Release_AfterAFastDrag_ShowsEveryCardNearTheView()
    {
        var scroller = ShowFilters().Scroller;

        for (var call = 0; call < 2; call++)
        {
            var point = PressAndDragFast(scroller);
            Assert.False(IsEveryCardNearTheViewIn(scroller));

            new MeasuredInput(WindowOf(scroller)).Release(point);
            TestServiceProviderFactory.Pump();

            Assert.True(IsEveryCardNearTheViewIn(scroller));
        }
    }

    [AvaloniaFact]
    public void Drag_TheBarSlowly_ShowsTheCards()
    {
        var scroller = ShowFilters().Scroller;
        var cards = Cards(scroller).Count;

        DragTheThumb(scroller, PressTheThumb(scroller), steps: 25, viewsPerStep: 0.08, pause: 30);

        Assert.True(Cards(scroller).Count > cards);
        Assert.True(IsEveryCardNearTheViewIn(scroller));
    }

    // A SliderCMiX moves its value itself and its thumb raises no event, so the test raises the events of a slider that drags its thumb.
    [AvaloniaFact]
    public void Drag_ASliderInACard_NeverWaits()
    {
        var scroller = ShowFilters().Scroller;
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

    [AvaloniaFact]
    public async Task Inspect_AnotherItemInAFastDrag_ShowsItsCards()
    {
        var screen = ShowFilters();
        ((Composition)screen.CompositionNode.Item!).LayerManager.Edits.AddItem(typeof(Layer));
        var other = screen.CompositionNode.Children.Single(node => node != screen.LayerNode);
        AddFilters((Layer)other.Item!);
        screen.Select(screen.LayerNode);

        PressAndDragFast(screen.Scroller);
        screen.Select(other);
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

    [AvaloniaFact]
    public void Detach_InAFastDrag_StopsListening()
    {
        var screen = ShowFilters();
        var inspector = new PanelInspector { DataContext = screen.Tree.Inspector };
        var window = windows.Add(new Window { Content = inspector, Width = 400, Height = 700 });
        window.Show();
        TestServiceProviderFactory.Pump();
        var scroller = inspector.FindControl<ScrollViewer>("scroller")!;

        var point = PressAndDragFast(scroller);
        window.Content = null;
        window.MouseUp(point, MouseButton.Left);
        var place = RemoveTheLastFilter(screen.Layer, scroller);
        window.Content = inspector;
        scroller.Offset = default;
        TestServiceProviderFactory.Pump();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        GarbageCollection.Collect();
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
        var screen = ShowFilters();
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
        var screen = ShowFilters();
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
            var screen = ShowFilters();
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
        var screen = ShowFilters();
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
        var screen = ShowFilters();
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
        var scroller = ShowFilters().Scroller;
        var window = WindowOf(scroller);
        var point = PressAndDragFast(scroller);
        var titles = InkFrame.CaptureWithNoTimer(window);
        Assert.All(PlacesWithTheirHeaderInView(scroller), place => Assert.True(ShowsATitle(titles, place)));

        new MeasuredInput(window).Release(point);
        TestServiceProviderFactory.Pump();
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
        var scroller = ShowFilters().Scroller;
        var place = CardPlaces.PlacesIn(scroller)[0];
        var size = place.Bounds.Size;
        InkFrame.Capture(WindowOf(scroller));

        var point = PressAndDragFast(scroller);
        Assert.NotNull(place.Card);
        Assert.False(place.IsCardInTheWindow);
        place.DropCard();
        DragTheThumb(scroller, point, steps: 4, viewsPerStep: -1, pause: FastPause);
        var frame = InkFrame.CaptureWithNoTimer(WindowOf(scroller));

        Assert.Null(place.Card);
        Assert.Equal(size, place.Bounds.Size);
        Assert.Contains(place, PlacesWithTheirHeaderInView(scroller));
        Assert.True(ShowsATitle(frame, place));
    }
}
