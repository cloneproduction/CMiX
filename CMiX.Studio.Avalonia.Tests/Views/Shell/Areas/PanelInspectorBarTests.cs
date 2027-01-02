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
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Performance;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Number;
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
        Assert.True(views > steps * viewsPerStep / 2, $"The drag moved the view by {views} view heights.");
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

        Assert.Equal(cards, Cards(scroller));
        Assert.All(PlacesNearTheView(scroller), place => Assert.Null(place.Card));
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
}
