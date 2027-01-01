// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Tests.Performance;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Shell.Keyboard;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Drag;
using CMiX.UI.Entries;
using CMiX.UI.Menus;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;
using LFOModulator = CMiX.Core.Modulation.Modulators.LFOModulator;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Areas;

// The inspector shows the places of the cards in the first frame, then the cards near the view. It keeps its scroll place.
public class PanelInspectorCardsTests : IDisposable
{
    // The cards of a layer with no body are not high enough for this place.
    private const double Place = 1000;

    // Every card of a layer of these tests is in view.
    private const double HighWindow = 8000;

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
        CardPlaces.MakeEveryOne(screen.Editor);
        return screen;
    }

    private PanelInspectorScreen ShowLayersInAHighWindow()
    {
        var screen = ShowLayers();
        screen.Window.Height = HighWindow;
        TestServiceProviderFactory.Pump();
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

    // Also the cards that are out of the window.
    private static List<Card> Cards(PanelInspectorScreen screen) => CardPlaces.CardsIn(screen.Editor);

    private static List<ContentControlNearView> Places(PanelInspectorScreen screen) => CardPlaces.PlacesIn(screen.Editor);

    private static List<object?> PlaceItems(PanelInspectorScreen screen) => Places(screen).Select(place => place.Content).ToList();

    // The items whose card is made with its body. A card that is not near the view is a logical child only.
    private static List<object?> CardItems(PanelInspectorScreen screen) =>
        Cards(screen).Where(card => CardPlaces.PlaceOf(card) is { IsEffectivelyVisible: true } && card is { HeaderToggle.Bounds.Height: > 0, Content: Control { Bounds.Height: > 0 } }).Select(card => card.DataContext).ToList();

    private static void ScrollTo(PanelInspectorScreen screen, double place)
    {
        screen.Scroller.Offset = new Vector(0, place);
        TestServiceProviderFactory.Pump();
        Assert.Equal(place, screen.Scroller.Offset.Y);
    }

    [AvaloniaFact]
    public void Inspect_ALayerWithFilters_ShowsThePlacesInTheFirstFrameAndEveryCardInViewAfterThePump()
    {
        var screen = ShowLayersInAHighWindow();

        for (var call = 1; call <= 2; call++)
        {
            var layer = LayerAt(screen, call % 2);
            InspectForOneFrame(screen, NodeAt(screen, call % 2));
            Assert.Equal(FiltersOf(layer), PlaceItems(screen));
            Assert.All(Places(screen), place => Assert.True(place.Bounds.Height > 0));
            Assert.Empty(Cards(screen));

            TestServiceProviderFactory.Pump();
            Assert.Equal(EveryCardOf(layer), PlaceItems(screen));
            Assert.Equal(EveryCardOf(layer), CardItems(screen));
        }
    }

    [AvaloniaFact]
    public void Inspect_AFilterWithModulators_ShowsTheirCardsAfterTheFirstFrame()
    {
        var screen = ShowLayersInAHighWindow();
        var layer = LayerAt(screen, 1);

        InspectForOneFrame(screen, NodeAt(screen, 1).Rows<FiltersGroup>()[1]);
        Assert.Equal(ModulatorsOf(layer), PlaceItems(screen));
        Assert.Empty(Cards(screen));

        TestServiceProviderFactory.Pump();
        Assert.Equal(ModulatorsOf(layer), CardItems(screen));
    }

    [AvaloniaFact]
    public void Inspect_AnotherLayerWhileCardsWait_ShowsOnlyTheCardsOfTheNewLayer()
    {
        var screen = ShowLayersInAHighWindow();
        InspectForOneFrame(screen, NodeAt(screen, 1));
        var waiting = Places(screen);
        Assert.Equal(3, waiting.Count);

        screen.Select(NodeAt(screen, 0));

        Assert.All(waiting, place => Assert.Null(CardPlaces.CardMadeIn(place)));
        Assert.Equal(EveryCardOf(LayerAt(screen, 0)), CardItems(screen));
    }

    [AvaloniaFact]
    public void Inspect_ALayerWithManyFilters_MakesOnlyTheCardsNearTheView()
    {
        var screen = ShowLayers();
        var layer = LayerAt(screen, 1);
        for (var i = 0; i < 7; i++)
            layer.TextureModifierManager.Edits.AddItem(typeof(Blur));

        InspectForOneFrame(screen, NodeAt(screen, 1));
        Assert.Equal(10, PlaceItems(screen).Count);
        Assert.Empty(Cards(screen));

        TestServiceProviderFactory.Pump();
        Assert.Contains(FiltersOf(layer)[0], CardItems(screen));
        Assert.DoesNotContain(FiltersOf(layer)[^1], CardItems(screen));
        Assert.Equal(CardPlaces.PlacesNearTheView(screen.Window, screen.Scroller).Select(place => place.Content), CardItems(screen));
    }

    // The bodies of these filters end with a section, with a list of modulators or with a row.
    [AvaloniaFact]
    public void Inspect_ALayerOfKnownFilters_GivesEachPlaceTheHeightOfItsCard()
    {
        var screen = ShowLayers();
        var layer = LayerAt(screen, 1);
        screen.Select(NodeAt(screen, 1));

        for (var call = 0; call < 2; call++)
        {
            var heights = PlaceHeights(screen, layer);
            screen.Select(NodeAt(screen, 2));
            InspectForOneFrame(screen, NodeAt(screen, 1));

            Assert.Empty(Cards(screen));
            Assert.Equal(heights, PlaceHeights(screen, layer));
        }
    }

    private static List<double> PlaceHeights(PanelInspectorScreen screen, Layer layer) =>
        Places(screen).Where(place => FiltersOf(layer).Contains(place.Content)).Select(place => place.Bounds.Height).ToList();

    // No height is known at the start. A place has the height of a card of the layer at most, or 300.
    [AvaloniaFact]
    public void Inspect_AFilterWithModulatorsOfUnknownHeight_KeepsTheContentBelowTheRealHeightsAndThePlaces()
    {
        const int modulators = 4;
        var screen = PanelInspectorScreen.Show(windows);
        screen.Layer.TextureModifierManager.Edits.AddItem(typeof(Wave));
        for (var i = 0; i < modulators; i++)
            ((IModulatable)FiltersOf(screen.Layer)[0]).ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        TestServiceProviderFactory.Pump();
        screen.Window.Height = HighWindow;
        var largest = 0d;
        void OnLayoutUpdated(object? sender, EventArgs e) => largest = Math.Max(largest, screen.Scroller.Extent.Height);

        screen.Scroller.LayoutUpdated += OnLayoutUpdated;
        screen.Select(screen.LayerNode);
        screen.Scroller.LayoutUpdated -= OnLayoutUpdated;

        Assert.Equal(modulators + 1, CardItems(screen).Count);
        var highestModulator = Places(screen).Skip(1).Max(place => place.Bounds.Height);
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

    // The second change comes before the first frame, or while the cards of the first item wait.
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
            Assert.Equal(EveryCardOf(LayerAt(screen, 0)), CardItems(screen));
            Assert.Equal(Place, screen.Scroller.Offset.Y);
        }
    }

    [AvaloniaFact]
    public void Remove_TheInspectedLayerWhileCardsWait_GivesNoError()
    {
        var screen = ShowLayersInAHighWindow();
        InspectForOneFrame(screen, NodeAt(screen, 1));

        ((Composition)screen.CompositionNode.Item!).LayerManager.Edits.RemoveItem(LayerAt(screen, 1));
        TestServiceProviderFactory.Pump();

        Assert.DoesNotContain(Places(screen), place => place.IsEffectivelyVisible && CardPlaces.CardMadeIn(place) is null);
        screen.Select(NodeAt(screen, 0));
        Assert.Equal(EveryCardOf(LayerAt(screen, 0)), CardItems(screen));
    }

    [AvaloniaFact]
    public void Press_TheKeysWhileCardsWait_MovesTheFocusAndKeepsIt()
    {
        var screen = ShowLayersInAHighWindow();
        var input = new MeasuredInput(screen.Window);
        InspectForOneFrame(screen, NodeAt(screen, 1).Rows<FiltersGroup>()[1]);
        Assert.Empty(Cards(screen));
        Places(screen)[0].ShowNow()!.Focus(NavigationMethod.Tab);

        input.PressKey(Key.Down, PhysicalKey.ArrowDown);
        var cards = Cards(screen);
        Assert.Equal(ModulatorsOf(LayerAt(screen, 1)), cards.Select(card => card.DataContext));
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

        TestServiceProviderFactory.Pump();
        Assert.Equal(cards, Cards(screen));
        Assert.Equal(ModulatorsOf(LayerAt(screen, 1)), CardItems(screen));
        Assert.True(focused.IsFocused);
    }

    [AvaloniaFact]
    public void AddItem_AFilterInTheInspector_ShowsItOpenWithItsRealHeight()
    {
        var screen = ShowLayers();
        var layer = LayerAt(screen, 0);
        screen.Scroller.ScrollToEnd();
        TestServiceProviderFactory.Pump();

        layer.TextureModifierManager.Edits.AddItem(typeof(Blur));
        RunFirstFrame();
        var card = Cards(screen)[^1];
        var height = card.Bounds.Height;
        card.BringIntoView();
        RunFirstFrame();

        Assert.Same(FiltersOf(layer)[^1], card.DataContext);
        Assert.Contains(card.DataContext, CardItems(screen));
        var bottom = card.TranslatePoint(new Point(0, height), screen.Scroller)!.Value.Y;
        TestServiceProviderFactory.Pump();
        Assert.Equal(height, card.Bounds.Height);
        Assert.True(bottom <= screen.Scroller.Bounds.Height, $"The card ends at {bottom} in a view of {screen.Scroller.Bounds.Height}.");
    }

    [AvaloniaFact]
    public void MoveItem_AFilterWithModulatorsInView_ShowsEveryCardInTheSameFrame()
    {
        var screen = ShowLayersInAHighWindow();
        var layer = LayerAt(screen, 0);
        var items = EveryCardOf(layer).ToHashSet();

        for (var call = 0; call < 2; call++)
        {
            layer.TextureModifierManager.Edits.MoveItem(1, 2 * call);
            RunFirstFrame();

            Assert.Equal(items, CardItems(screen).Cast<IControl>().ToHashSet());
        }
    }

    // The view leaves the window while the cards wait. It then listens to nothing.
    [AvaloniaFact]
    public void Hide_TheInspectorWhileCardsWait_StopsListening()
    {
        var screen = ShowLayers();
        ScrollTo(screen, Place);
        InspectForOneFrame(screen, NodeAt(screen, 1));
        var editor = screen.Editor;
        var places = Places(screen);
        Assert.NotEmpty(places);

        TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Settings, PanelSidePosition.Right);

        Assert.Empty(screen.Window.GetVisualDescendants().OfType<PanelInspector>());
        Assert.All(places, place => Assert.Null(CardPlaces.CardMadeIn(place)));
        Assert.False(editor.IsSet(Layoutable.MinHeightProperty));
        editor.Content = null;
        Assert.False(editor.IsSet(Layoutable.MinHeightProperty));
    }

    [AvaloniaFact]
    public void Detach_AnInspectorThatHoldsTheHeight_ReleasesItAndShowsTheCardsWhenItComesBack()
    {
        var screen = ShowLayers();
        var inspector = new PanelInspector { DataContext = screen.Tree.Inspector };
        var window = new Window { Content = inspector, Width = 400, Height = HighWindow };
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
            var places = CardPlaces.PlacesIn(editor);
            Assert.Equal(EveryCardOf(LayerAt(screen, call % 2)), places.Select(place => place.Content));
            Assert.All(places, place => Assert.NotNull(CardPlaces.CardMadeIn(place)));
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

    private static bool IsInTheWindow(Card card) => CardPlaces.CardInTheWindow(CardPlaces.PlaceOf(card)!) is not null;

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
    public void Inspect_AFilterWithManyModulators_KeepsOnlyTheCardsNearTheViewInTheWindow()
    {
        const int modulators = 100;
        const int mostCardsOut = 24;
        const int mostControls = 15000;
        var screen = ShowModulators(Enumerable.Repeat(typeof(LFOModulator), modulators));

        foreach (var place in Places(screen))
            Assert.NotNull(place.ShowNow());
        TestServiceProviderFactory.Pump();
        Assert.Equal(modulators, Places(screen).Count);
        Assert.InRange(Cards(screen).Count(card => !IsInTheWindow(card)), 1, mostCardsOut);
        screen.Scroller.Offset = new Vector(0, Places(screen)[3].TranslatePoint(default, (Visual)screen.Scroller.Content!)!.Value.Y);
        TestServiceProviderFactory.Pump();
        Assert.InRange(Cards(screen).Count(IsInTheWindow), 1, 5);
        var controls = screen.Window.GetVisualDescendants().Count();
        Assert.True(controls < mostControls, $"The window has {controls} controls.");
    }

    private static void RunIdleJobs() => Dispatcher.UIThread.RunJobs(DispatcherPriority.ApplicationIdle);

    // A reference to each card that a place makes from now on.
    private static List<WeakReference> WatchMadeCards(PanelInspectorScreen screen)
    {
        var made = new List<WeakReference>();
        foreach (var place in Places(screen))
            place.CardShown += (_, card) => made.Add(new WeakReference(card));
        return made;
    }

    [AvaloniaFact]
    public void Inspect_AFilterWith100Modulators_MakesOnlyTheCardsNearTheViewAlsoAfterTheIdleJobs()
    {
        var screen = ShowModulators(Enumerable.Repeat(typeof(LFOModulator), 100));
        screen.Window.Height = 1000;
        ShowPlacesAgain(screen);
        var made = WatchMadeCards(screen);

        RunIdleJobs();
        RunIdleJobs();
        GarbageCollection.Collect();

        var near = CardPlaces.PlacesNearTheView(screen.Window, screen.Scroller).Count;
        Assert.InRange(made.Count(card => card.IsAlive), 1, near);
        Assert.Equal(Cards(screen).Count, made.Count);
    }

    // Of the items of the list. The card of the selected item also counts when it is far.
    private static void AssertOnlyTheCardsNearTheViewAndTheSelectedOneAreMade(PanelInspectorScreen screen, PrefabManager list)
    {
        var allowed = CardPlaces.PlacesNearTheView(screen.Window, screen.Scroller).Select(place => place.Content).Append(list.SelectedItem).ToHashSet();
        var made = Cards(screen).Select(card => card.DataContext).Where(item => list.ManagerData.Items.Contains(item)).ToList();
        Assert.NotEmpty(made);
        Assert.Subset(allowed, made.ToHashSet());
    }

    [AvaloniaFact]
    public void Redo_OfManyModulatorsInOneStep_MakesOnlyTheCardsNearTheViewAndTheSelectedOne()
    {
        const int added = 60;
        var screen = ShowModulators([typeof(LFOModulator)]);
        screen.Window.Height = 2500;
        TestServiceProviderFactory.Pump();
        var list = ModulatorListOf(screen);
        using (screen.UndoManager.Capture())
            for (var i = 0; i < added; i++)
                list.Edits.AddItem(typeof(LFOModulator));
        screen.UndoManager.Undo();
        TestServiceProviderFactory.Pump();
        Assert.Single(Places(screen));

        screen.UndoManager.Redo();
        list.SelectAt(added);
        RunFirstFrame();

        Assert.Equal(added + 1, Places(screen).Count);
        AssertOnlyTheCardsNearTheViewAndTheSelectedOneAreMade(screen, list);
        Assert.Contains(list.ManagerData.Items[1], CardItems(screen));
        Assert.Subset(CardItems(screen).ToHashSet(), CardPlaces.PlacesNearTheView(screen.Window, screen.Scroller).Select(place => place.Content).ToHashSet());
        Assert.Contains(list.SelectedItem, CardItems(screen));
        RunIdleJobs();
        AssertOnlyTheCardsNearTheViewAndTheSelectedOneAreMade(screen, list);
    }

    // The filter comes back with its modulators as one new item of a list that shows another filter.
    [AvaloniaFact]
    public void Undo_OfTheRemovalOfAFilterWithManyModulators_MakesOnlyTheCardsNearTheViewAndTheSelectedOne()
    {
        const int modulators = 60;
        var screen = ShowModulators(Enumerable.Repeat(typeof(LFOModulator), modulators));
        var filters = screen.Layer.TextureModifierManager;
        filters.Edits.AddItem(typeof(Blur));
        screen.Window.Height = 2500;
        screen.Select(screen.LayerNode);
        var filter = (Wave)filters.ManagerData.Items[0];
        filters.Edits.RemoveItem(filter);
        TestServiceProviderFactory.Pump();
        Assert.Single(Places(screen));

        screen.UndoManager.Undo();
        RunFirstFrame();

        var list = filter.ModulatorManager;
        Assert.Same(filter, filters.ManagerData.Items[0]);
        Assert.Equal(modulators + 2, Places(screen).Count);
        AssertOnlyTheCardsNearTheViewAndTheSelectedOneAreMade(screen, list);
        Assert.Contains(list.ManagerData.Items[0], CardItems(screen));
        RunIdleJobs();
        AssertOnlyTheCardsNearTheViewAndTheSelectedOneAreMade(screen, list);
    }

    [AvaloniaFact]
    public void Inspect_AFilterWhoseSelectedModulatorIsFarFromTheView_DoesNotMakeItsCard()
    {
        var screen = ShowPlaces();
        ModulatorListOf(screen).SelectAt(ManyModulators - 1);

        ShowPlacesAgain(screen);
        TestServiceProviderFactory.Pump();

        Assert.Null(CardPlaces.CardMadeIn(Places(screen)[^1]));
    }

    // The place of the scroll is in the middle of cards that were never made.
    [AvaloniaFact]
    public void Inspect_AnotherFilterWithManyModulatorsWhenScrolledDown_KeepsTheScrollPlace()
    {
        const double place = 5000;
        var screen = ShowModulators(Enumerable.Repeat(typeof(LFOModulator), 40));
        screen.Layer.TextureModifierManager.Edits.DuplicateItem(FiltersOf(screen.Layer)[0]);
        // The height of a modulator is known from here.
        Places(screen)[0].ShowNow();
        TestServiceProviderFactory.Pump();
        ScrollTo(screen, place);

        foreach (var index in new[] { 1, 0, 1 })
        {
            InspectForOneFrame(screen, screen.LayerNode.Rows<FiltersGroup>()[index]);
            Assert.Equal(place, screen.Scroller.Offset.Y);
            var inView = Places(screen).First(part => TopInView(screen.Scroller, part) >= 0);
            var top = TopInView(screen.Scroller, inView);

            TestServiceProviderFactory.Pump();
            Assert.Equal(top, TopInView(screen.Scroller, inView));
            Assert.Equal(place, screen.Scroller.Offset.Y);
            Assert.False(screen.Editor.IsSet(Layoutable.MinHeightProperty));
            Assert.False(((Control)screen.Scroller.Content!).IsSet(Layoutable.MinHeightProperty));
            Assert.All(screen.Editor.GetVisualDescendants().OfType<ItemsControl>(), list => Assert.False(list.IsSet(Layoutable.MinHeightProperty)));
        }
    }

    // Every card is made, and the arrows also go over the cards that are out of the window.
    [AvaloniaFact]
    public void Press_TheArrowsOverCardsOutOfView_GoesToEachHeader()
    {
        var screen = ShowModulators(Enumerable.Repeat(typeof(LFOModulator), 8));
        var input = new MeasuredInput(screen.Window);
        CardPlaces.MakeEveryOne(screen.Editor);
        var cards = Cards(screen);
        Places(screen)[0].ShowNow()!.Focus(NavigationMethod.Tab);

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

    private const int ManyModulators = 20;

    private static PrefabManager ModulatorListOf(PanelInspectorScreen screen) => ((IModulatable)FiltersOf(screen.Layer)[0]).ModulatorManager;

    private static TreeNode FilterNodeOf(PanelInspectorScreen screen) => screen.LayerNode.Rows<FiltersGroup>()[0];

    // The inspector of a filter with modulators after one frame: no card is made.
    private PanelInspectorScreen ShowPlaces()
    {
        var screen = ShowModulators(Enumerable.Repeat(typeof(LFOModulator), ManyModulators));
        ShowPlacesAgain(screen);
        return screen;
    }

    private static void ShowPlacesAgain(PanelInspectorScreen screen)
    {
        screen.Select(screen.CompositionNode);
        InspectForOneFrame(screen, FilterNodeOf(screen));
        Assert.Equal(ModulatorListOf(screen).ManagerData.Items, PlaceItems(screen));
        Assert.Empty(Cards(screen));
    }

    private static void AssertFocusOnTheHeaderOf(PanelInspectorScreen screen, object item)
    {
        var focused = Assert.IsAssignableFrom<Control>(screen.Window.FocusManager!.GetFocusedElement());
        Assert.True(PanelCurrentItem.IsTitle(focused), $"The focus is on {focused}.");
        Assert.Same(item, focused.FindAncestorOfType<Card>()!.DataContext);
    }

    private static void AssertFocusIsInView(PanelInspectorScreen screen)
    {
        var focused = (Control)screen.Window.FocusManager!.GetFocusedElement()!;
        Assert.InRange(TopInView(screen.Scroller, focused), 0, screen.Scroller.Viewport.Height - focused.Bounds.Height);
    }

    private static IControl EditTheList(PanelInspectorScreen screen, string edit)
    {
        var list = ModulatorListOf(screen);
        switch (edit)
        {
            case "add":
                list.Edits.AddItem(typeof(LFOModulator));
                return list.ManagerData.Items[^1];
            case "duplicate":
                return list.Edits.DuplicateItem(list.ManagerData.Items[1]);
            case "move":
                list.Edits.MoveItem(5, 1);
                return list.ManagerData.Items[1];
            default:
                screen.UndoManager.Undo();
                return list.ManagerData.Items[1];
        }
    }

    [AvaloniaTheory]
    [InlineData("add")]
    [InlineData("duplicate")]
    [InlineData("move")]
    [InlineData("undo of a removal")]
    public void Edit_TheListWhileEveryCardWaits_ShowsTheCardInTheSameFrameWithItsMenuItsKeysAndItsSelection(string edit)
    {
        var screen = ShowPlaces();
        var list = ModulatorListOf(screen);
        if (edit == "undo of a removal")
        {
            list.SelectAt(1);
            list.Edits.RemoveItem(list.ManagerData.Items[1]);
            ShowPlacesAgain(screen);
        }

        var item = EditTheList(screen, edit);
        list.SelectAt(list.ManagerData.Items.IndexOf(item));
        RunFirstFrame();

        var card = Assert.Single(Cards(screen));
        Assert.Same(item, card.DataContext);
        Assert.Equal([item], CardItems(screen));
        Assert.True(IsInTheWindow(card));
        Assert.True(card.IsSelected);
        Assert.True(ContextMenuOpener.HasMenu(card));
        card.HeaderToggle!.Focus(NavigationMethod.Tab);
        new MeasuredInput(screen.Window).PressKey(Key.Delete, PhysicalKey.Delete);
        RunFirstFrame();
        Assert.DoesNotContain(item, list.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Press_TheArrowsOverCardsThatAreNotMade_MakesEachCardAndFocusesItsHeader()
    {
        var screen = ShowPlaces();
        var input = new MeasuredInput(screen.Window);
        var items = ModulatorListOf(screen).ManagerData.Items.Take(8).ToList();
        Places(screen)[0].ShowNow()!.Focus(NavigationMethod.Tab);

        for (var i = 1; i < items.Count; i++)
        {
            input.PressKey(Key.Down, PhysicalKey.ArrowDown);
            RunFirstFrame();
            AssertFocusOnTheHeaderOf(screen, items[i]);
            AssertFocusIsInView(screen);
            Assert.Equal(items.Take(i + 1), Cards(screen).Select(card => card.DataContext));
        }

        ShowPlacesAgain(screen);
        Places(screen)[7].ShowNow()!.Focus(NavigationMethod.Tab);
        for (var i = 6; i >= 0; i--)
        {
            input.PressKey(Key.Up, PhysicalKey.ArrowUp);
            RunFirstFrame();
            AssertFocusOnTheHeaderOf(screen, items[i]);
            AssertFocusIsInView(screen);
        }
    }

    [AvaloniaFact]
    public void FocusPanel_WhileEveryCardWaits_NeverFocusesAPlace()
    {
        var screen = ShowPlaces();
        var panel = screen.Inspector.FindAncestorOfType<PanelSide>()!;
        // The title of the list cannot take the focus here, so only places are left.
        foreach (var title in panel.GetVisualDescendants().OfType<Control>().Where(PanelCurrentItem.IsTitle).ToList())
            title.Focusable = false;
        Assert.IsType<ContentControlNearView>(PanelCurrentItem.Before(panel, new Button()));
        Assert.Null(PanelCurrentItem.FirstOf(panel));

        var header = Places(screen)[2].ShowNow();
        Assert.Same(header, PanelCurrentItem.FirstOf(panel));
        screen.Window.PanelFocus!.FocusPanel(panel);

        Assert.True(header!.IsFocused);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void FocusTarget_OfAListWhoseSelectedCardIsNotInTheWindow_ShowsThisCardAndGivesItsHeader(bool wasMade)
    {
        const int selected = 15;
        var screen = ShowPlaces();
        ModulatorListOf(screen).SelectAt(selected);
        RunFirstFrame();
        if (wasMade)
            Places(screen)[selected].ShowNow();
        TestServiceProviderFactory.Pump();
        Assert.Null(CardPlaces.CardInTheWindow(Places(screen)[selected]));
        Assert.Equal(wasMade, CardPlaces.CardMadeIn(Places(screen)[selected]) is not null);

        var target = screen.Editor.GetVisualDescendants().OfType<ListCard>().Single().FocusTarget(null);

        var card = target!.FindAncestorOfType<Card>()!;
        Assert.Same(ModulatorListOf(screen).SelectedItem, card.DataContext);
        Assert.True(card.IsSelected);
        Assert.Same(card.HeaderToggle, target);
        Assert.True(target.Focus(NavigationMethod.Tab));
        TestServiceProviderFactory.Pump();
        AssertFocusOnTheHeaderOf(screen, card.DataContext!);
    }

    [AvaloniaFact]
    public void SelectAt_ACardThatIsNotMadeWithTheFocusOnAHeader_MovesTheFocusToItsHeader()
    {
        var screen = ShowPlaces();
        Places(screen)[0].ShowNow()!.Focus(NavigationMethod.Tab);

        ModulatorListOf(screen).SelectAt(15);
        RunFirstFrame();

        AssertFocusOnTheHeaderOf(screen, ModulatorListOf(screen).ManagerData.Items[15]);
        Assert.Equal(2, Cards(screen).Count);
    }

    // The window shows the first card and the places below it. The input draws no frame, so no other card is made.
    [AvaloniaFact]
    public void Drag_ACardToAPlaceBetweenCardsThatAreNotMade_DropsItAtTheLineAndTheUndoBringsItBack()
    {
        var screen = ShowPlaces();
        screen.Window.Height = 1800;
        RunFirstFrame();
        var places = Places(screen);
        screen.Scroller.Offset = new Vector(0, places[0].TranslatePoint(default, (Visual)screen.Scroller.Content!)!.Value.Y);
        var header = places[0].ShowNow()!;
        RunFirstFrame();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Assert.True(ListBoxReorder.CanMove(Assert.Single(Cards(screen))));
        var items = ModulatorListOf(screen).ManagerData.Items.ToList();
        var input = new MeasuredInput(screen.Window);
        var start = header.TranslatePoint(new Point(header.Bounds.Width / 2, header.Bounds.Height / 2), screen.Window)!.Value;
        var list = places[0].FindAncestorOfType<ItemsControl>()!;

        input.Move(start);
        input.Press(start);
        input.Drag(start + new Vector(0, 10));
        input.Drag(places[2].TranslatePoint(new Point(start.X, 20), screen.Window)!.Value.WithX(start.X));
        RunFirstFrame();
        var line = AdornerLayer.GetAdornerLayer(list)!.Children.Single(part => part.GetType().Name == "InsertionIndicator");
        var gap = (Top(places[1]) + places[1].Bounds.Height + Top(places[2])) / 2;
        Assert.Equal(gap, (double)line.GetType().GetProperty("LineY")!.GetValue(line)!, 1);
        Assert.Single(Cards(screen));
        input.Release(places[2].TranslatePoint(new Point(start.X, 20), screen.Window)!.Value.WithX(start.X));
        RunFirstFrame();
        Assert.Equal([items[1], items[0], .. items.Skip(2)], ModulatorListOf(screen).ManagerData.Items);
        Assert.Equal(ModulatorListOf(screen).ManagerData.Items, PlaceItems(screen));
        Assert.Contains(items[0], CardItems(screen));

        screen.UndoManager.Undo();
        RunFirstFrame();
        Assert.Equal(items, PlaceItems(screen));

        double Top(Visual place) => place.TranslatePoint(default, list)!.Value.Y;
    }

    [AvaloniaFact]
    public void IsExpanded_OfAnItem_IsTheStateOfItsPlaceWhileTheCardWaitsAndWhileItIsOut()
    {
        var screen = ShowPlaces();
        var modulator = (LFOModulator)ModulatorListOf(screen).ManagerData.Items[^1];
        var place = Places(screen)[^1];

        for (var call = 0; call < 2; call++)
        {
            Assert.True(place.IsOpen);
            var height = place.Bounds.Height;

            modulator.IsExpanded = false;
            RunFirstFrame();
            Assert.False(place.IsOpen);
            Assert.True(place.Bounds.Height < height / 2, $"The place goes from {height} to {place.Bounds.Height}.");

            modulator.IsExpanded = true;
            TestServiceProviderFactory.Pump();
            Assert.Equal(height, place.Bounds.Height);
            Assert.Equal(call == 1, CardPlaces.CardMadeIn(place) is not null);

            place.ShowNow();
            TestServiceProviderFactory.Pump();
            Assert.Null(CardPlaces.CardInTheWindow(place));
        }
    }

    [AvaloniaFact]
    public void Inspect_AFilterWithAClosedCard_BuildsNoBodyUntilTheUserOpensIt()
    {
        var screen = ShowModulators([typeof(LFOModulator), typeof(LFOModulator)]);
        var modulator = (LFOModulator)ModulatorListOf(screen).ManagerData.Items[0];
        modulator.IsExpanded = false;
        screen.Window.Height = HighWindow;
        ShowPlacesAgain(screen);
        TestServiceProviderFactory.Pump();
        var card = Cards(screen)[0];
        Assert.Empty(((Control)card.Content!).GetVisualDescendants());

        modulator.IsExpanded = true;
        Places(screen)[0].ShowNow();

        Assert.Single(card.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.LFOModulator>());
    }

    // The place of the filter was there in the first frame, so its modulators are not new.
    [AvaloniaFact]
    public void ShowNow_OfAFilterWithModulators_LetsItsModulatorsWait()
    {
        var screen = ShowLayers();
        InspectForOneFrame(screen, NodeAt(screen, 1));

        Places(screen)[1].ShowNow();

        Assert.Equal(EveryCardOf(LayerAt(screen, 1)), PlaceItems(screen));
        Assert.Equal([FiltersOf(LayerAt(screen, 1))[1]], Cards(screen).Select(card => card.DataContext));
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

    // A check runs after each layout, before the next card. The text is in the card of the highest place that starts in view.
    [AvaloniaTheory]
    [InlineData("one type", 0.3)]
    [InlineData("one type", 0.6)]
    [InlineData("one type", 0.8)]
    [InlineData("one type", 1)]
    [InlineData("many types", 0.3)]
    [InlineData("many types", 0.6)]
    [InlineData("many types", 0.8)]
    [InlineData("many types", 1)]
    public void Scroll_WhileTheCardsOfFiltersCome_KeepsTheTextInViewInItsPlace(string kind, double part)
    {
        var screen = PanelInspectorScreen.Show(windows);
        AddManyFilters(screen.Layer, kind);
        TestServiceProviderFactory.Pump();
        screen.Window.Height = 3000;
        InspectForOneFrame(screen, screen.LayerNode);
        var scroller = screen.Scroller;
        scroller.Offset = new Vector(0, scroller.Extent.Height * part);
        RunFirstFrame();
        Places(screen).First(place => TopInView(scroller, place) >= 0).ShowNow();
        var before = CardItems(screen).Count;
        var text = HighestTextInView(scroller)!;
        var top = TopInView(scroller, text);

        var moves = new List<double>();
        void Check() => moves.Add(TopInView(scroller, text) - top);
        void OnLayoutUpdated(object? sender, EventArgs e) => Dispatcher.UIThread.Post(Check, DispatcherPriority.Input);
        scroller.LayoutUpdated += OnLayoutUpdated;
        Dispatcher.UIThread.RunJobs(DispatcherPriority.ContextIdle);
        scroller.LayoutUpdated -= OnLayoutUpdated;
        Check();

        var came = CardItems(screen).Count - before;
        Assert.True(came > 5, $"Only {came} cards came.");
        Assert.True(moves.Count >= came, $"{moves.Count} checks for {came} cards.");
        Assert.True(moves.All(move => move == 0), $"The largest move is {moves.MaxBy(Math.Abs)}, the last one {moves[^1]}.");

        // The heights are free now. Only the end of the real content can move the view.
        TestServiceProviderFactory.Pump();
        var move = TopInView(scroller, text) - top;
        var isAtTheEnd = scroller.Offset.Y == scroller.Extent.Height - scroller.Viewport.Height;
        Assert.True(move == 0 || isAtTheEnd, $"The release moves the view by {move}.");
        Assert.False(((Control)scroller.Content!).IsSet(Layoutable.MinHeightProperty));
        Assert.False(screen.Editor.IsSet(Layoutable.MinHeightProperty));
    }

    // The inspector knows the height of a Wave with modulators. The Waves of this layer have none, so their cards are lower than their places.
    // The last place is at the top of the view and its card is in, but no job of the release ran.
    private (PanelInspectorScreen Screen, Control Place) ShowTheEndOfALayerWithLowCards()
    {
        var screen = ShowLayers();
        var layer = LayerAt(screen, 2);
        for (var i = 0; i < 3; i++)
            layer.TextureModifierManager.Edits.AddItem(typeof(Wave));
        // Higher than the last card and the sections below the filters.
        screen.Window.Height = 1200;
        screen.Select(screen.CompositionNode);
        InspectForOneFrame(screen, NodeAt(screen, 2));
        var place = Places(screen)[^1];
        screen.Scroller.Offset += new Vector(0, TopInView(screen.Scroller, place));
        RunFirstFrame();
        Assert.Equal(0, TopInView(screen.Scroller, place));
        Assert.Empty(Cards(screen));

        Dispatcher.UIThread.RunJobs(DispatcherPriority.ContextIdle);
        Assert.Contains(place.Content, CardItems(screen));
        Assert.Equal(0, TopInView(screen.Scroller, place));
        Assert.True(((Control)screen.Scroller.Content!).IsSet(Layoutable.MinHeightProperty));
        return (screen, place);
    }

    [AvaloniaFact]
    public void Scroll_AtTheEndOfALayerWithLowCards_GoesToTheEndWhenTheCardsInViewAreIn()
    {
        var (screen, place) = ShowTheEndOfALayerWithLowCards();

        TestServiceProviderFactory.Pump();

        Assert.False(((Control)screen.Scroller.Content!).IsSet(Layoutable.MinHeightProperty));
        Assert.Equal(screen.Scroller.Extent.Height - screen.Scroller.Viewport.Height, screen.Scroller.Offset.Y);
        Assert.True(TopInView(screen.Scroller, place) > 0);
    }

    [AvaloniaFact]
    public void Hide_TheInspectorThatHoldsTheEndOfTheContent_ReleasesTheHeight()
    {
        var (screen, _) = ShowTheEndOfALayerWithLowCards();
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
