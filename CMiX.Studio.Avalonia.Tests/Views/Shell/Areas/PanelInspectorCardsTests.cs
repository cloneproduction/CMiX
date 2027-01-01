// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Tests.Performance;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Entries;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Areas;

// The inspector shows the headers of the cards in the first frame, then their bodies in turn. It keeps its scroll place.
public class PanelInspectorCardsTests : IDisposable
{
    // The headers of a layer with no body are not high enough for this place.
    private const double Place = 1000;

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    // Two layers with a Blur, a Wave with two modulators and a Mosaic, and one layer with no filter. The inspector shows the first one.
    private PanelInspectorScreen ShowLayers()
    {
        var screen = PanelInspectorScreen.Show(windows);
        var stack = ((Composition)screen.CompositionNode.Item!).LayerManager;
        stack.Edits.AddItem(typeof(Layer));
        stack.Edits.AddItem(typeof(Layer));
        AddFilters(LayerAt(screen, 0));
        AddFilters(LayerAt(screen, 1));
        TestServiceProviderFactory.Pump();
        screen.Window.Height = 500;
        screen.Select(NodeAt(screen, 0));
        return screen;
    }

    private static void AddFilters(Layer layer)
    {
        layer.TextureModifierManager.Edits.AddItem(typeof(Blur));
        layer.TextureModifierManager.Edits.AddItem(typeof(Wave));
        layer.TextureModifierManager.Edits.AddItem(typeof(Mosaic));
        var modulators = ((IModulatable)FiltersOf(layer)[1]).ModulatorManager;
        modulators.Edits.AddItem(typeof(LFOModulator));
        modulators.Edits.AddItem(typeof(LFOModulator));
    }

    private static Layer LayerAt(PanelInspectorScreen screen, int index) => (Layer)NodeAt(screen, index).Item!;

    private static TreeNode NodeAt(PanelInspectorScreen screen, int index) => screen.CompositionNode.Children[index];

    private static IReadOnlyList<IControl> FiltersOf(Layer layer) => layer.TextureModifierManager.ManagerData.Items;

    private static IReadOnlyList<IControl> ModulatorsOf(Layer layer) => ((IModulatable)FiltersOf(layer)[1]).ModulatorManager.ManagerData.Items;

    private static List<IControl> EveryCardOf(Layer layer) =>
        [FiltersOf(layer)[0], FiltersOf(layer)[1], .. ModulatorsOf(layer), FiltersOf(layer)[2]];

    // The change of the inspected item, and the jobs down to the input: the layout is done, and the frame can draw.
    private static void InspectForOneFrame(PanelInspectorScreen screen, TreeNode node)
    {
        screen.Tree.Inspector.Inspect(node);
        RunFirstFrame();
    }

    private static void RunFirstFrame() => Dispatcher.UIThread.RunJobs(DispatcherPriority.Input);

    // Also the cards in a body that is out of the window.
    private static List<Card> Cards(PanelInspectorScreen screen) => CardBodies.CardsIn(screen.Editor);

    private static List<object?> CardItems(PanelInspectorScreen screen) => Cards(screen).Select(card => card.DataContext).ToList();

    // The items whose body is made. A body that is not near the view is a logical child only.
    private static List<object?> BodyItems(PanelInspectorScreen screen) =>
        Cards(screen).Where(card => BodyOf(card) is { IsEffectivelyVisible: true } body && ViewIn(body) is { Bounds.Height: > 0 }).Select(card => card.DataContext).ToList();

    private static ContentControlInTurn? BodyOf(Card card) => card.GetVisualDescendants().OfType<ContentControlInTurn>().FirstOrDefault();

    private static Control? ViewIn(ContentControlInTurn body) => body.GetLogicalChildren().OfType<Control>().SingleOrDefault();

    private static void ScrollTo(PanelInspectorScreen screen, double place)
    {
        screen.Scroller.Offset = new Vector(0, place);
        TestServiceProviderFactory.Pump();
        Assert.Equal(place, screen.Scroller.Offset.Y);
    }

    [AvaloniaFact]
    public void Inspect_ALayerWithFilters_ShowsTheHeadersInTheFirstFrameAndEveryBodyAfterThePump()
    {
        var screen = ShowLayers();

        for (var call = 1; call <= 2; call++)
        {
            var layer = LayerAt(screen, call % 2);
            InspectForOneFrame(screen, NodeAt(screen, call % 2));
            Assert.Equal(FiltersOf(layer), CardItems(screen));
            Assert.All(Cards(screen), card => Assert.True(card.HeaderToggle!.Bounds.Height > 0));
            Assert.Empty(BodyItems(screen));

            TestServiceProviderFactory.Pump();
            Assert.Equal(EveryCardOf(layer), CardItems(screen));
            Assert.Equal(EveryCardOf(layer), BodyItems(screen));
        }
    }

    [AvaloniaFact]
    public void Inspect_AFilterWithModulators_ShowsTheirBodiesInTurn()
    {
        var screen = ShowLayers();
        var layer = LayerAt(screen, 1);

        InspectForOneFrame(screen, NodeAt(screen, 1).Rows<FiltersGroup>()[1]);
        Assert.Equal(ModulatorsOf(layer), CardItems(screen));
        Assert.Empty(BodyItems(screen));

        TestServiceProviderFactory.Pump();
        Assert.Equal(ModulatorsOf(layer), BodyItems(screen));
    }

    [AvaloniaFact]
    public void Inspect_AnotherLayerWhileBodiesWait_ShowsOnlyTheBodiesOfTheNewLayer()
    {
        var screen = ShowLayers();
        InspectForOneFrame(screen, NodeAt(screen, 1));
        var waiting = Cards(screen).Select(BodyOf).ToList();
        Assert.Equal(3, waiting.Count);

        screen.Select(NodeAt(screen, 0));

        Assert.All(waiting, body => Assert.Null(ViewIn(body!)));
        Assert.Equal(EveryCardOf(LayerAt(screen, 0)), BodyItems(screen));
    }

    [AvaloniaFact]
    public void Inspect_ALayerWithManyFilters_ShowsTheBodiesInViewThenTheOthers()
    {
        var screen = ShowLayers();
        var layer = LayerAt(screen, 1);
        for (var i = 0; i < 7; i++)
            layer.TextureModifierManager.Edits.AddItem(typeof(Blur));

        InspectForOneFrame(screen, NodeAt(screen, 1));
        Assert.Equal(10, CardItems(screen).Count);
        Assert.Empty(BodyItems(screen));

        Dispatcher.UIThread.RunJobs(DispatcherPriority.Background);
        Assert.Contains(FiltersOf(layer)[0], BodyItems(screen));
        Assert.DoesNotContain(FiltersOf(layer)[^1], BodyItems(screen));

        TestServiceProviderFactory.Pump();
        Assert.Equal(12, BodyItems(screen).Count);
    }

    // The bodies of these filters end with a section, with a list of modulators or with a row.
    [AvaloniaFact]
    public void Inspect_ALayerOfKnownFilters_GivesEachCardItsHeightBeforeItsBody()
    {
        var screen = ShowLayers();
        var layer = LayerAt(screen, 1);
        screen.Select(NodeAt(screen, 1));

        for (var call = 0; call < 2; call++)
        {
            var heights = CardHeights(screen, layer);
            screen.Select(NodeAt(screen, 2));
            InspectForOneFrame(screen, NodeAt(screen, 1));

            Assert.Empty(BodyItems(screen));
            Assert.Equal(heights, CardHeights(screen, layer));
        }
    }

    private static List<double> CardHeights(PanelInspectorScreen screen, Layer layer) =>
        Cards(screen).Where(card => FiltersOf(layer).Contains(card.DataContext)).Select(card => card.Bounds.Height).ToList();

    // No height is known at the start. A place has the height of a body of the layer at most, or 300.
    [AvaloniaFact]
    public void Inspect_AFilterWithModulatorsOfUnknownHeight_KeepsTheContentBelowTheRealHeightsAndThePlaces()
    {
        const int modulators = 4;
        var screen = PanelInspectorScreen.Show(windows);
        screen.Layer.TextureModifierManager.Edits.AddItem(typeof(Wave));
        for (var i = 0; i < modulators; i++)
            ((IModulatable)FiltersOf(screen.Layer)[0]).ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        TestServiceProviderFactory.Pump();
        var largest = 0d;
        void OnLayoutUpdated(object? sender, EventArgs e) => largest = Math.Max(largest, screen.Scroller.Extent.Height);

        screen.Scroller.LayoutUpdated += OnLayoutUpdated;
        screen.Select(screen.LayerNode);
        screen.Scroller.LayoutUpdated -= OnLayoutUpdated;

        Assert.Equal(modulators + 1, BodyItems(screen).Count);
        var highestModulator = Cards(screen).Skip(1).Max(card => BodyOf(card)!.Bounds.Height);
        var bound = screen.Scroller.Extent.Height + modulators * Math.Max(300, highestModulator);
        Assert.True(largest <= bound, $"The largest height is {largest}, the bound is {bound}.");
    }

    // A layer takes the view of the layer before it. After an entity it gets a new view.
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Inspect_AnotherLayerWhenScrolledDown_KeepsTheScrollOffset(bool anotherKindBetween)
    {
        var screen = ShowLayers();
        var height = screen.Scroller.Extent.Height;
        ScrollTo(screen, Place);

        for (var call = 1; call <= 2; call++)
        {
            if (anotherKindBetween)
                InspectForOneFrame(screen, screen.Rows<EntitiesGroup>()[0]);
            InspectForOneFrame(screen, NodeAt(screen, call % 2));
            Assert.Equal(Place, screen.Scroller.Offset.Y);

            TestServiceProviderFactory.Pump();
            Assert.Equal(Place, screen.Scroller.Offset.Y);
            Assert.Equal(height, screen.Scroller.Extent.Height);
        }
    }

    // The second change comes before the first frame, or while the bodies of the first item wait.
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Inspect_TwoItemsDirectlyOneAfterTheOther_KeepsTheOffsetAndNoHeightOfTheFirst(bool frameBetween)
    {
        var screen = ShowLayers();
        var height = screen.Scroller.Extent.Height;
        ScrollTo(screen, Place);

        for (var call = 1; call <= 2; call++)
        {
            screen.Tree.Inspector.Inspect(NodeAt(screen, 2));
            if (frameBetween)
                RunFirstFrame();
            InspectForOneFrame(screen, NodeAt(screen, call % 2));
            Assert.Equal(Place, screen.Scroller.Offset.Y);

            TestServiceProviderFactory.Pump();
            Assert.Equal(Place, screen.Scroller.Offset.Y);
            Assert.Equal(height, screen.Scroller.Extent.Height);
            Assert.False(screen.Editor.IsSet(Layoutable.MinHeightProperty));
        }
    }

    [AvaloniaFact]
    public void Inspect_AShorterItem_LeavesNoSpaceBelowIt()
    {
        var screen = ShowLayers();
        screen.Select(NodeAt(screen, 2));
        var content = screen.Editor.Presenter!.Child!;
        var height = content.DesiredSize.Height;

        for (var call = 0; call < 2; call++)
        {
            screen.Select(NodeAt(screen, 0));
            Assert.True(screen.Editor.DesiredSize.Height > height);

            screen.Select(NodeAt(screen, 2));
            Assert.Equal(height, screen.Editor.DesiredSize.Height);
        }
    }

    [AvaloniaFact]
    public void Inspect_TheSameItemAgain_ChangesNothing()
    {
        var screen = ShowLayers();
        ScrollTo(screen, Place);
        var cards = Cards(screen);

        for (var call = 0; call < 2; call++)
        {
            InspectForOneFrame(screen, NodeAt(screen, 0));

            Assert.False(screen.Editor.IsSet(Layoutable.MinHeightProperty));
            Assert.Equal(cards, Cards(screen));
            Assert.Equal(EveryCardOf(LayerAt(screen, 0)), BodyItems(screen));
            Assert.Equal(Place, screen.Scroller.Offset.Y);
        }
    }

    [AvaloniaFact]
    public void Remove_TheInspectedLayerWhileBodiesWait_GivesNoError()
    {
        var screen = ShowLayers();
        InspectForOneFrame(screen, NodeAt(screen, 1));

        ((Composition)screen.CompositionNode.Item!).LayerManager.Edits.RemoveItem(LayerAt(screen, 1));
        TestServiceProviderFactory.Pump();

        Assert.DoesNotContain(Cards(screen), card => card.IsEffectivelyVisible && BodyOf(card) is { } body && ViewIn(body) is null);
        screen.Select(NodeAt(screen, 0));
        Assert.Equal(EveryCardOf(LayerAt(screen, 0)), BodyItems(screen));
    }

    [AvaloniaFact]
    public void Press_TheKeysWhileBodiesWait_MovesTheFocusAndKeepsIt()
    {
        var screen = ShowLayers();
        var input = new MeasuredInput(screen.Window);
        InspectForOneFrame(screen, NodeAt(screen, 1));
        var cards = Cards(screen);
        cards[0].HeaderToggle!.Focus(NavigationMethod.Tab);

        input.PressKey(Key.Down, PhysicalKey.ArrowDown);
        Assert.True(cards[1].HeaderToggle!.IsFocused);
        input.PressKey(Key.Up, PhysicalKey.ArrowUp);
        Assert.True(cards[0].HeaderToggle!.IsFocused);
        input.PressKey(Key.Escape, PhysicalKey.Escape);
        Assert.True(cards[0].HeaderToggle!.IsFocused);

        // The next stop is a button of the same header.
        input.PressKey(Key.Tab, PhysicalKey.Tab);
        var focused = Assert.IsAssignableFrom<Control>(screen.Window.FocusManager!.GetFocusedElement());
        Assert.True(focused is { IsEffectivelyVisible: true, IsFocused: true });
        Assert.True(cards[0].IsInHeader(focused.FindAncestorOfType<EntryContent>()));
        Assert.Empty(BodyItems(screen));

        TestServiceProviderFactory.Pump();
        Assert.Equal(EveryCardOf(LayerAt(screen, 1)), BodyItems(screen));
        Assert.True(focused.IsFocused);
    }

    [AvaloniaFact]
    public void AddItem_AFilterInTheInspector_ShowsItOpenWithItsRealHeight()
    {
        var screen = ShowLayers();
        var layer = LayerAt(screen, 0);

        layer.TextureModifierManager.Edits.AddItem(typeof(Blur));
        RunFirstFrame();
        var card = Cards(screen)[^1];
        var height = card.Bounds.Height;
        card.BringIntoView();
        RunFirstFrame();

        Assert.Same(FiltersOf(layer)[^1], card.DataContext);
        Assert.Contains(card.DataContext, BodyItems(screen));
        var bottom = card.TranslatePoint(new Point(0, height), screen.Scroller)!.Value.Y;
        TestServiceProviderFactory.Pump();
        Assert.Equal(height, card.Bounds.Height);
        Assert.True(bottom <= screen.Scroller.Bounds.Height, $"The card ends at {bottom} in a view of {screen.Scroller.Bounds.Height}.");
    }

    [AvaloniaFact]
    public void MoveItem_AFilterWithModulators_ShowsEveryBodyInTheSameFrame()
    {
        var screen = ShowLayers();
        var layer = LayerAt(screen, 0);
        var items = EveryCardOf(layer).ToHashSet();

        for (var call = 0; call < 2; call++)
        {
            layer.TextureModifierManager.Edits.MoveItem(1, 2 * call);
            RunFirstFrame();

            Assert.Equal(items, BodyItems(screen).Cast<IControl>().ToHashSet());
        }
    }

    // The view leaves the window while the bodies wait. It then listens to nothing.
    [AvaloniaFact]
    public void Hide_TheInspectorWhileBodiesWait_StopsListening()
    {
        var screen = ShowLayers();
        ScrollTo(screen, Place);
        InspectForOneFrame(screen, NodeAt(screen, 1));
        var editor = screen.Editor;
        var bodies = Cards(screen).Select(BodyOf).ToList();

        TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Settings, PanelSidePosition.Right);

        Assert.Empty(screen.Window.GetVisualDescendants().OfType<PanelInspector>());
        Assert.All(bodies, body => Assert.Null(ViewIn(body!)));
        Assert.False(editor.IsSet(Layoutable.MinHeightProperty));
        editor.Content = null;
        Assert.False(editor.IsSet(Layoutable.MinHeightProperty));
    }

    [AvaloniaFact]
    public void Detach_AnInspectorThatHoldsTheHeight_ReleasesItAndShowsTheBodiesWhenItComesBack()
    {
        var screen = ShowLayers();
        var inspector = new PanelInspector { DataContext = screen.Tree.Inspector };
        var window = new Window { Content = inspector, Width = 400, Height = 500 };
        window.Show();
        TestServiceProviderFactory.Pump();
        var editor = inspector.FindControl<ContentControl>("editor")!;

        for (var call = 1; call <= 2; call++)
        {
            InspectForOneFrame(screen, NodeAt(screen, call % 2));
            Assert.True(editor.IsSet(Layoutable.MinHeightProperty));

            window.Content = null;
            Assert.False(editor.IsSet(Layoutable.MinHeightProperty));
            window.Content = inspector;
            TestServiceProviderFactory.Pump();

            Assert.False(editor.IsSet(Layoutable.MinHeightProperty));
            var bodies = editor.GetVisualDescendants().OfType<ContentControlInTurn>().ToList();
            Assert.Equal(EveryCardOf(LayerAt(screen, call % 2)), bodies.Select(body => body.Content));
            Assert.All(bodies, body => Assert.NotNull(ViewIn(body)));
        }
        window.Close();
    }

    // The tab Textures has a scroll area of its own.
    [AvaloniaFact]
    public void Select_AnotherTextureInItsTabWhenScrolledDown_KeepsTheScrollOffset()
    {
        const double place = 500;
        var (_, window, viewModel) = windows.ShowMainWindow();
        var textures = viewModel.TextureManager;
        for (var i = 0; i < 2; i++)
        {
            textures.Edits.AddItem(typeof(CheckerBoard));
            for (var j = 0; j < 4; j++)
                ((CheckerBoard)textures.ManagerData.Items[i]).TextureModifierManager.Edits.AddItem(typeof(Blur));
        }
        var tabs = TestServiceProviderFactory.MainTabControl(window);
        tabs.SelectedIndex = 1;
        TestServiceProviderFactory.Pump();
        var scroller = tabs.GetVisualDescendants().OfType<ListCard>().First().FindAncestorOfType<ScrollViewer>()!;
        scroller.Offset = new Vector(0, place);
        TestServiceProviderFactory.Pump();
        var height = scroller.Extent.Height;

        for (var i = 0; i < 2; i++)
        {
            textures.SelectAt(i);
            RunFirstFrame();
            Assert.Equal(place, scroller.Offset.Y);

            TestServiceProviderFactory.Pump();
            Assert.Equal(place, scroller.Offset.Y);
            Assert.Equal(height, scroller.Extent.Height);
        }
    }

    private static bool IsInTheWindow(Card card) => BodyOf(card)!.GetVisualChildren().Any();

    // Shows the filter of a new layer, with these modulators.
    private PanelInspectorScreen ShowModulators(IEnumerable<Type> types)
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.Layer.TextureModifierManager.Edits.AddItem(typeof(Wave));
        foreach (var type in types)
            ((IModulatable)FiltersOf(screen.Layer)[0]).ModulatorManager.Edits.AddItem(type);
        TestServiceProviderFactory.Pump();
        screen.Window.Height = 500;
        screen.Select(screen.LayerNode.Rows<FiltersGroup>()[0]);
        return screen;
    }

    [AvaloniaFact]
    public void Inspect_AFilterWithManyModulators_KeepsOnlyTheBodiesNearTheViewInTheWindow()
    {
        const int modulators = 100;
        const int mostControls = 15000;
        var screen = ShowModulators(Enumerable.Repeat(typeof(LFOModulator), modulators));

        Assert.Equal(modulators, BodyItems(screen).Count);
        screen.Scroller.Offset = new Vector(0, Cards(screen)[3].TranslatePoint(default, (Visual)screen.Scroller.Content!)!.Value.Y);
        TestServiceProviderFactory.Pump();
        Assert.InRange(Cards(screen).Count(IsInTheWindow), 1, 5);
        var controls = screen.Window.GetVisualDescendants().Count();
        Assert.True(controls < mostControls, $"The window has {controls} controls.");
    }

    // Every header is in the window, so the arrows go over the cards whose body is out of it.
    [AvaloniaFact]
    public void Press_TheArrowsOverCardsOutOfView_GoesToEachHeader()
    {
        var screen = ShowModulators(Enumerable.Repeat(typeof(LFOModulator), 8));
        var input = new MeasuredInput(screen.Window);
        var cards = Cards(screen);
        cards[0].HeaderToggle!.Focus(NavigationMethod.Tab);

        foreach (var card in cards.Skip(1))
        {
            input.PressKey(Key.Down, PhysicalKey.ArrowDown);
            TestServiceProviderFactory.Pump();
            Assert.True(card.HeaderToggle!.IsFocused);
        }

        input.PressKey(Key.Tab, PhysicalKey.Tab);
        var focused = Assert.IsAssignableFrom<Control>(screen.Window.FocusManager!.GetFocusedElement());
        Assert.Same(cards[^1], focused.FindAncestorOfType<Card>());
        Assert.False(IsInTheWindow(cards[0]));
        Assert.True(IsInTheWindow(cards[^1]));
    }

    // The filters of the layer of a scroll test: some have a list of modulators in the body.
    private static void AddManyFilters(Layer layer, string kind)
    {
        Type[] types = kind == "many types" ? [typeof(Blur), typeof(Wave), typeof(Mosaic), typeof(ColorCurves), typeof(Kaleidoscope)] : [typeof(Wave)];
        for (var i = 0; i < 15; i++)
            layer.TextureModifierManager.Edits.AddItem(types[i % types.Length]);

        if (kind == "many types")
            return;

        for (var i = 1; i < 15; i += 3)
            for (var j = 0; j < 2; j++)
                ((IModulatable)FiltersOf(layer)[i]).ModulatorManager.Edits.AddItem(typeof(LFOModulator));
    }

    // A check runs after each layout, before the next body. The text is the highest one in view, before the first body when a header is in view.
    [AvaloniaTheory]
    [InlineData("one type", 0.3)]
    [InlineData("one type", 0.6)]
    [InlineData("one type", 0.8)]
    [InlineData("one type", 1)]
    [InlineData("many types", 0.3)]
    [InlineData("many types", 0.6)]
    [InlineData("many types", 0.8)]
    [InlineData("many types", 1)]
    public void Scroll_WhileTheBodiesOfFiltersCome_KeepsTheTextInViewInItsPlace(string kind, double part)
    {
        var screen = PanelInspectorScreen.Show(windows);
        AddManyFilters(screen.Layer, kind);
        TestServiceProviderFactory.Pump();
        screen.Window.Height = 500;
        InspectForOneFrame(screen, screen.LayerNode);
        var scroller = screen.Scroller;
        scroller.Offset = new Vector(0, scroller.Extent.Height * part);
        RunFirstFrame();
        if (HighestTextInView(scroller) is null)
            Dispatcher.UIThread.RunJobs(DispatcherPriority.Background);
        var before = BodyItems(screen).Count;
        var text = HighestTextInView(scroller)!;
        var top = TopInView(scroller, text);

        var moves = new List<double>();
        void Check() => moves.Add(TopInView(scroller, text) - top);
        void OnLayoutUpdated(object? sender, EventArgs e) => Dispatcher.UIThread.Post(Check, DispatcherPriority.Input);
        scroller.LayoutUpdated += OnLayoutUpdated;
        Dispatcher.UIThread.RunJobs(DispatcherPriority.ContextIdle);
        scroller.LayoutUpdated -= OnLayoutUpdated;
        Check();

        var came = BodyItems(screen).Count - before;
        Assert.True(came > 5, $"Only {came} bodies came.");
        Assert.True(moves.Count >= came, $"{moves.Count} checks for {came} bodies.");
        Assert.True(moves.All(move => move == 0), $"The largest move is {moves.MaxBy(Math.Abs)}, the last one {moves[^1]}.");

        // The heights are free now. Only the end of the real content can move the view.
        TestServiceProviderFactory.Pump();
        var move = TopInView(scroller, text) - top;
        var isAtTheEnd = scroller.Offset.Y == scroller.Extent.Height - scroller.Viewport.Height;
        Assert.True(move == 0 || isAtTheEnd, $"The release moves the view by {move}.");
        Assert.False(((Control)scroller.Content!).IsSet(Layoutable.MinHeightProperty));
        Assert.False(screen.Editor.IsSet(Layoutable.MinHeightProperty));
    }

    // The inspector knows the height of a Wave with modulators. The Waves of this layer have none, so their bodies are lower than their places.
    // The last header is at the top of the view, and every body is in, but no job of the release ran.
    private (PanelInspectorScreen Screen, Control Header) ShowTheEndOfALayerWithLowBodies()
    {
        var screen = ShowLayers();
        var layer = LayerAt(screen, 2);
        for (var i = 0; i < 3; i++)
            layer.TextureModifierManager.Edits.AddItem(typeof(Wave));
        // Higher than the last card and the sections below the filters.
        screen.Window.Height = 1200;
        screen.Select(screen.CompositionNode);
        InspectForOneFrame(screen, NodeAt(screen, 2));
        var header = Cards(screen)[^1].HeaderToggle!;
        screen.Scroller.Offset += new Vector(0, TopInView(screen.Scroller, header));
        RunFirstFrame();
        Assert.Equal(0, TopInView(screen.Scroller, header));
        Assert.Empty(BodyItems(screen));

        Dispatcher.UIThread.RunJobs(DispatcherPriority.ContextIdle);
        Assert.Equal(3, BodyItems(screen).Count);
        Assert.Equal(0, TopInView(screen.Scroller, header));
        Assert.True(((Control)screen.Scroller.Content!).IsSet(Layoutable.MinHeightProperty));
        return (screen, header);
    }

    [AvaloniaFact]
    public void Scroll_AtTheEndOfALayerWithLowBodies_GoesToTheEndWhenEveryBodyIsIn()
    {
        var (screen, header) = ShowTheEndOfALayerWithLowBodies();

        TestServiceProviderFactory.Pump();

        Assert.False(((Control)screen.Scroller.Content!).IsSet(Layoutable.MinHeightProperty));
        Assert.Equal(screen.Scroller.Extent.Height - screen.Scroller.Viewport.Height, screen.Scroller.Offset.Y);
        Assert.True(TopInView(screen.Scroller, header) > 0);
    }

    [AvaloniaFact]
    public void Hide_TheInspectorThatHoldsTheEndOfTheContent_ReleasesTheHeight()
    {
        var (screen, _) = ShowTheEndOfALayerWithLowBodies();
        var content = (Control)screen.Scroller.Content!;

        TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Settings, PanelSidePosition.Right);

        Assert.False(content.IsSet(Layoutable.MinHeightProperty));
    }

    private static TextBlock? HighestTextInView(ScrollViewer scroller) =>
        scroller.GetVisualDescendants().OfType<TextBlock>()
            .Where(text => text is { IsEffectivelyVisible: true, Bounds.Height: > 0 } && TopInView(scroller, text) is var top && top >= 0 && top < scroller.Viewport.Height)
            .MinBy(text => TopInView(scroller, text));

    // From the content and the offset, so a check does no layout and reads a new offset.
    private static double TopInView(ScrollViewer scroller, Visual part) =>
        Math.Round(part.TranslatePoint(default, (Visual)scroller.Content!)!.Value.Y - scroller.Offset.Y, 6);
}
