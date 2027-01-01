// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Core.Entities;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Popups.Input;
using Xunit;
using Camera = CMiX.Core.Rendering.Cameras.Camera;
using Entity = CMiX.Core.Entities.Entity;
using LFOModulator = CMiX.Core.Modulation.Modulators.LFOModulator;
using LightEntity = CMiX.Core.Rendering.Lights.LightEntity;
using TextEntity = CMiX.Core.Entities.TextEntity;
using Wave = CMiX.Core.Texturing.Filters.Wave;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Areas;

// A card leaves the window when it is not in view, and comes back as the same control with the values of now.
public class KeptBodyTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static List<ContentControlInTurn> PlacesOf(PanelInspectorScreen screen) => CardBodies.PlacesIn(screen.Editor);

    private static Control? InTheWindow(ContentControlInTurn control) => CardBodies.BodyInTheWindow(control);

    private static void ScrollTo(PanelInspectorScreen screen, double place)
    {
        var end = screen.Scroller.Extent.Height - screen.Scroller.Viewport.Height;
        screen.Scroller.Offset = new Vector(0, Math.Clamp(place, 0, end));
        TestServiceProviderFactory.Pump();
    }

    private static double PlaceOf(PanelInspectorScreen screen, Visual part) =>
        part.TranslatePoint(default, (Visual)screen.Scroller.Content!)!.Value.Y;

    // The values and the texts that the body of a card shows, from the top.
    private static List<string> ShownBy(Control card) =>
        ((Control)((Card)card).Content!).GetSelfAndVisualDescendants().OfType<Control>().Where(control => control.IsEffectivelyVisible).Select(ShownValueOf).OfType<string>().ToList();

    private static string? ShownValueOf(Control control) => control switch
    {
        DragValue drag => $"drag {drag.Value}",
        RangeBase range => $"range {range.Value}",
        ToggleButton toggle => $"toggle {toggle.IsChecked}",
        SelectingItemsControl list => $"list {list.SelectedIndex}",
        TextBlock text => $"text {text.Text}",
        _ => null
    };

    // The values of an item and of its parts, but not of the items in its lists.
    private static IEnumerable<object> ValuesIn(object owner, int depth)
    {
        foreach (var property in owner.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetIndexParameters().Length > 0 || property.Name is "Hidden" or "IsExpanded" or "Name" || property.GetValue(owner) is not IControl value)
                continue;

            if (Next(value) is not null)
                yield return value;
            else if (depth > 0 && value is not PrefabManager)
                foreach (var inner in ValuesIn(value, depth - 1))
                    yield return inner;
        }
    }

    // Another value for a number or a switch, a choice or a text. Null for each other value.
    private static object? Next(object value) => value switch
    {
        GenericValue<float> number => number.Value == 0.25f ? 0.5f : 0.25f,
        GenericValue<double> number => number.Value == 0.25 ? 0.5 : 0.25,
        GenericValue<int> number => number.Value + 1,
        GenericValue<bool> flag => !flag.Value,
        GenericValue<string> text => text.Value + "new",
        _ => NextChoice(value.GetType().GetProperty("Value")?.GetValue(value))
    };

    private static object? NextChoice(object? choice)
    {
        if (choice is not Enum)
            return null;

        var all = Enum.GetValues(choice.GetType()).Cast<object>().ToList();
        return all[(all.IndexOf(choice) + 1) % all.Count];
    }

    private enum ValueKind { NumberOrSwitch, Choice, Text }

    private static ValueKind KindOf(object next) => next switch
    {
        Enum => ValueKind.Choice,
        string => ValueKind.Text,
        _ => ValueKind.NumberOrSwitch
    };

    private static RedisAddress NewAddress(PrefabManager addresses)
    {
        addresses.Edits.AddItem(typeof(RedisAddress));
        return (RedisAddress)addresses.ManagerData.Items[^1];
    }

    // The value of a Redis modulator is its address.
    private static void ChangeValuesOf(object item, ValueKind kind)
    {
        if (item is RedisModulatorBase redis)
            redis.SelectedAddress = NewAddress(redis.Registry.AddressManager);
        foreach (var value in ValuesIn(item, 3).Where(value => KindOf(Next(value)!) == kind).ToList())
            value.GetType().GetProperty("Value")!.SetValue(value, Next(value));
        TestServiceProviderFactory.Pump();
    }

    // A new card of the item at the same place.
    private static List<string> ShownByANewCard(ContentControlInTurn control)
    {
        var item = control.Content;
        control.SetCurrentValue(ContentControl.ContentProperty, null);
        control.SetCurrentValue(ContentControl.ContentProperty, item);
        TestServiceProviderFactory.Pump();
        return ShownBy(InTheWindow(control)!);
    }

    // Changes the values while the card is out, and gives true when the card shows a new value after its return.
    private static bool ShowsANewValueAfterTheReturn(PanelInspectorScreen screen, ContentControlInTurn control, ValueKind kind)
    {
        ScrollTo(screen, PlaceOf(screen, control));
        var card = InTheWindow(control);
        Assert.NotNull(card);
        var before = ShownBy(card);

        var isLow = PlaceOf(screen, control) > screen.Scroller.Extent.Height / 2;
        ScrollTo(screen, isLow ? 0 : double.MaxValue);
        Assert.True(InTheWindow(control) is null, $"The card of {control.Content} does not leave the window.");
        ChangeValuesOf(control.Content!, kind);

        ScrollTo(screen, PlaceOf(screen, control));
        Assert.Same(card, InTheWindow(control));
        var after = ShownBy(card);
        Assert.Equal(ShownByANewCard(control), after);
        Assert.NotSame(card, InTheWindow(control));
        return !before.SequenceEqual(after);
    }

    // Gives the names of the types whose card shows a new value after its return. A card that shows no number and no switch shows a choice or a text.
    private static List<string> CheckEveryCard(PanelInspectorScreen screen, TreeNode node, IReadOnlyCollection<Type> types)
    {
        screen.Window.Height = 500;
        screen.Select(node);
        return PlacesOf(screen).DistinctBy(control => control.Content!.GetType())
            .Where(control => types.Contains(control.Content!.GetType())).ToList()
            .Where(control => Enum.GetValues<ValueKind>().Any(kind => ShowsANewValueAfterTheReturn(screen, control, kind)))
            .Select(control => control.Content!.GetType().Name).ToList();
    }

    private static void AssertChecked(int count, IReadOnlyCollection<Type> types, List<string> found)
    {
        var missing = types.Select(type => type.Name).Except(found).ToList();
        Assert.True(missing.Count == 0, "These cards do not show a new value: " + string.Join(", ", missing));
        Assert.Equal(count, found.Count);
    }

    [AvaloniaFact]
    public void Return_OfTheCardOfEveryModulator_ShowsTheSameControlWithTheNewValues()
    {
        var types = AddableTypes.ForInterface(typeof(IModulator));
        var screen = PanelInspectorScreen.Show(windows);
        screen.Layer.TextureModifierManager.Edits.AddItem(typeof(Wave));
        var modulators = ((IModulatable)screen.Layer.TextureModifierManager.ManagerData.Items[0]).ModulatorManager;
        foreach (var type in types)
            modulators.Edits.AddItem(type);

        AssertChecked(12, types, CheckEveryCard(screen, screen.Rows<FiltersGroup>()[0], types));
    }

    // Two halves, so they can run at the same time.
    [AvaloniaTheory]
    [InlineData(0, 34)]
    [InlineData(1, 33)]
    public void Return_OfTheCardOfEveryFilter_ShowsTheSameControlWithTheNewValues(int half, int count)
    {
        var types = AddableTypes.ForInterface(typeof(ITextureFilter)).Where((_, index) => index % 2 == half).ToList();
        var screen = PanelInspectorScreen.Show(windows);
        foreach (var type in types)
            screen.Layer.TextureModifierManager.Edits.AddItem(type);

        AssertChecked(count, types, CheckEveryCard(screen, screen.LayerNode, types));
    }

    [AvaloniaFact]
    public void Return_OfTheCardOfEveryModifier_ShowsTheSameControlWithTheNewValues()
    {
        var types = AddableTypes.AllModifiers().Where(type => !CardItems.IsFilter(type)).ToList();
        var screen = PanelInspectorScreen.Show(windows);
        var layer = screen.Layer;
        var owners = new List<(IModifiable Owner, TreeNode Node)>
        {
            (layer, screen.LayerNode),
            ((IModifiable)layer.ModelEntityManager.ManagerData.Items.OfType<Entity>().First(), NodeOf(screen, typeof(Entity))),
            ((IModifiable)layer.ModelEntityManager.ManagerData.Items.OfType<TextEntity>().First(), NodeOf(screen, typeof(TextEntity))),
            ((IModifiable)layer.CameraManager.ManagerData.Items[0], NodeOf(screen, typeof(Camera))),
            ((IModifiable)layer.LightManager.ManagerData.Items[0], NodeOf(screen, typeof(LightEntity)))
        };

        var left = types.ToHashSet();
        var found = new List<string>();
        foreach (var (owner, node) in owners)
        {
            var held = left.Where(type => ListRules.CanHold(owner.GetType(), type)).ToList();
            if (held.Count == 0)
                continue;

            // Enough cards, so each card has a place far from the view.
            for (var added = 0; added < 8; added += held.Count)
                foreach (var type in held)
                    owner.ModifierManager.Edits.AddItem(type);
            found.AddRange(CheckEveryCard(screen, node, held));
            left.ExceptWith(held);
        }

        Assert.Empty(left);
        AssertChecked(19, types, found);
    }

    private static TreeNode NodeOf(PanelInspectorScreen screen, Type type)
    {
        IEnumerable<TreeNode> WithChildren(TreeNode node) => node.Children.SelectMany(WithChildren).Prepend(node);
        return WithChildren(screen.LayerNode).First(node => node.Item?.GetType() == type);
    }

    // A filter with modulators. No modulator has a color, so the color popup is in a list of filters with a color.
    private (PanelInspectorScreen Screen, Card Card) ShowAListFor(string use, int count)
    {
        var screen = PanelInspectorScreen.Show(windows);
        var filters = screen.Layer.TextureModifierManager;
        var isColor = use == "color popup";
        var cards = filters;
        if (!isColor)
        {
            filters.Edits.AddItem(typeof(Wave));
            cards = ((IModulatable)filters.ManagerData.Items[0]).ModulatorManager;
        }

        for (var i = 0; i < count; i++)
            cards.Edits.AddItem(isColor ? typeof(CMiX.Core.Texturing.Filters.Ascii) : typeof(LFOModulator));
        screen.Window.Height = 500;
        screen.Select(isColor ? screen.LayerNode : screen.Rows<FiltersGroup>()[0]);
        var place = PlacesOf(screen)[0];
        Assert.Equal(count, PlacesOf(screen).Count);
        ScrollTo(screen, PlaceOf(screen, place));
        screen.Window.Settle();
        return (screen, (Card)InTheWindow(place)!);
    }

    // Starts the use, and gives the action that ends it.
    private static Action Start(string use, PanelInspectorScreen screen, Card card)
    {
        var window = screen.Window;
        var header = (Control)card.HeaderToggle!;
        switch (use)
        {
            case "focus":
                header.Focus(NavigationMethod.Tab);
                return () => { };
            case "drag":
                var at = window.CenterOf(header);
                var list = card.FindAncestorOfType<ListCard>()!;
                window.MouseMove(at);
                window.MouseDown(at, MouseButton.Left);
                window.MouseMove(at + new Vector(0, 20), RawInputModifiers.LeftMouseButton);
                Assert.True(list.IsDragging);
                return () =>
                {
                    Assert.True(list.IsDragging);
                    window.Press(PhysicalKey.Escape);
                    Assert.False(list.IsDragging);
                    window.MouseUp(at, MouseButton.Left);
                };
            case "card menu":
                window.RightClick(header);
                break;
            case "open list":
                card.GetVisualDescendants().OfType<ComboBox>().First(part => part.IsEffectivelyVisible).IsDropDownOpen = true;
                break;
            default:
                card.GetVisualDescendants().OfType<SelectorColor>().First().GetVisualDescendants().OfType<ToggleButtonPopup>().First().IsChecked = true;
                break;
        }

        window.Settle();
        return EndOfTheOpenPopup(window);
    }

    private static Action EndOfTheOpenPopup(Window window)
    {
        var popup = PopupSessions.In(window)!.Open.Single();
        return () =>
        {
            Assert.True(popup.IsOpen);
            popup.Close();
        };
    }

    [AvaloniaTheory]
    [InlineData("drag", 20)]
    [InlineData("drag", 100)]
    [InlineData("focus", 20)]
    [InlineData("focus", 100)]
    [InlineData("open list", 20)]
    [InlineData("open list", 100)]
    [InlineData("color popup", 20)]
    [InlineData("color popup", 100)]
    [InlineData("card menu", 20)]
    [InlineData("card menu", 100)]
    public void Scroll_ACardInUseOutOfTheView_StaysInTheWindowUntilTheUseEnds(string use, int count)
    {
        var (screen, card) = ShowAListFor(use, count);
        var place = CardBodies.PlaceOf(card)!;
        var end = Start(use, screen, card);

        ScrollTo(screen, double.MaxValue);
        screen.Window.Settle();
        Assert.Same(card, InTheWindow(place));

        end();
        screen.Window.FocusManager!.ClearFocus();
        PlacesOf(screen)[^1].ShowNow()!.Focus();
        TestServiceProviderFactory.Pump();
        Assert.Null(InTheWindow(place));
        Assert.Same(card, CardBodies.BodyMadeIn(place));
    }

    // Only the view knows the height that the user gives to a text box with its grip.
    [AvaloniaFact]
    public void Return_OfACardWithAResizedTextBox_KeepsItsHeight()
    {
        const double height = 150;
        var screen = PanelInspectorScreen.Show(windows);
        var text = screen.Layer.ModelEntityManager.ManagerData.Items.OfType<TextEntity>().First();
        for (var i = 0; i < 10; i++)
            ((IModifiable)text).ModifierManager.Edits.AddItem(typeof(CMiX.Core.Modulation.Modifiers.SplitModifier));
        screen.Window.Height = 500;
        screen.Select(NodeOf(screen, typeof(TextEntity)));
        var place = PlacesOf(screen).First(control => control.Content is CMiX.Core.Modulation.Modifiers.SplitModifier);
        ScrollTo(screen, PlaceOf(screen, place));
        var card = place.Card!;
        var box = card.GetVisualDescendants().OfType<TextBoxResizable>().First().GetVisualDescendants().OfType<TextBox>().First();
        box.Height = height;

        for (var call = 0; call < 2; call++)
        {
            ScrollTo(screen, double.MaxValue);
            Assert.Null(InTheWindow(place));
            ScrollTo(screen, PlaceOf(screen, place));
            Assert.Same(card, InTheWindow(place));
            Assert.Equal(height, box.Bounds.Height);
        }
    }

    // Every card is made and most are out of the window. In a list of 30 some cards are gone already. Gives the cards and the items that must be free after the change.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<WeakReference> ShowAFilterThen(string change, PanelInspectorScreen screen, int count)
    {
        screen.Layer.TextureModifierManager.Edits.AddItem(typeof(Wave));
        var filter = screen.Layer.TextureModifierManager.ManagerData.Items[^1];
        for (var i = 0; i < count; i++)
            ((IModulatable)filter).ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        TestServiceProviderFactory.Pump();
        screen.Select(screen.Rows<FiltersGroup>()[^1]);

        CardBodies.MakeEveryOne(screen.Editor);
        var places = PlacesOf(screen);
        Assert.Equal(count, places.Count);
        Assert.True(places.Count(place => InTheWindow(place) is null) > 6);
        ScrollTo(screen, 1500);
        places = places.Where(place => place.Card is not null).ToList();
        if (change == "the modulator is removed")
        {
            var place = places.First(place => InTheWindow(place) is null);
            List<WeakReference> removed = [new(place), new(place.Card), new(place.Content)];
            ((IModulatable)filter).ModulatorManager.Edits.RemoveItem((IControl)place.Content!);
            screen.UndoManager.Clear();
            TestServiceProviderFactory.Pump();
            return removed;
        }

        var references = places.Select(place => new WeakReference(place.Card!)).Append(new WeakReference(filter)).ToList();
        if (change == "the panel goes")
            TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Settings, PanelSidePosition.Right);
        screen.Tree.Inspector.Inspect(screen.Rows<CamerasGroup>()[0]);
        screen.Tree.Selection.SelectedNode = screen.Rows<CamerasGroup>()[0];
        screen.Layer.TextureModifierManager.Edits.RemoveItem(filter);
        screen.UndoManager.Clear();
        TestServiceProviderFactory.Pump();
        return references;
    }

    [AvaloniaTheory]
    [InlineData("another item is inspected", 12)]
    [InlineData("another item is inspected", 30)]
    [InlineData("the modulator is removed", 12)]
    [InlineData("the modulator is removed", 30)]
    [InlineData("the panel goes", 12)]
    [InlineData("the panel goes", 30)]
    public void Change_WhileCardsAreOutOfTheWindow_LetsTheCardsAndTheRemovedItemLeaveTheMemory(string change, int count)
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.Window.Height = 500;

        var references = ShowAFilterThen(change, screen, count);
        for (var i = 0; i < 4 && references.Any(reference => reference.IsAlive); i++)
        {
            GarbageCollection.Collect();
            // A frame makes the renderer forget the entries that left the window.
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            TestServiceProviderFactory.Pump();
        }
        GarbageCollection.Collect();

        Assert.Equal(0, references.Count(reference => reference.IsAlive));
    }

    // The number of cards that stay out of the window.
    private const int MostCardsOut = 24;

    private static IModulatable AddAFilter(PanelInspectorScreen screen, int modulators)
    {
        var filters = screen.Layer.TextureModifierManager;
        filters.Edits.AddItem(typeof(Wave));
        var filter = (IModulatable)filters.ManagerData.Items[^1];
        for (var i = 0; i < modulators; i++)
            filter.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        return filter;
    }

    // A weak reference to each card that was made. The test calls Look after each change.
    private sealed class MadeCards(PanelInspectorScreen screen)
    {
        private readonly List<WeakReference> cards = [];

        [MethodImpl(MethodImplOptions.NoInlining)]
        public void Look()
        {
            var known = cards.Select(card => card.Target).ToHashSet();
            cards.AddRange(CardBodies.CardsIn(screen.Editor).Where(card => !known.Contains(card)).Select(card => new WeakReference(card)));
        }

        public int Made => cards.Count;

        // A frame makes the renderer forget the entries that left the window.
        public int Alive()
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            TestServiceProviderFactory.Pump();
            GarbageCollection.Collect();
            return cards.Count(card => card.IsAlive);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int CountInTheWindow(PanelInspectorScreen screen) =>
        screen.Editor.GetVisualDescendants().OfType<ContentControlInTurn>().Count(place => InTheWindow(place) is not null);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int CountNearTheView(PanelInspectorScreen screen) => CardBodies.PlacesNearTheView(screen.Window, screen.Scroller).Count;

    private static void AssertTheCardsOutAreInTheLimit(PanelInspectorScreen screen, MadeCards cards)
    {
        var (alive, inTheWindow) = (cards.Alive(), CountInTheWindow(screen));
        Assert.True(alive <= MostCardsOut + inTheWindow, $"{alive} cards live, {inTheWindow} are in the window, {cards.Made} were made.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool ShowsACardInView(PanelInspectorScreen screen)
    {
        var view = new Rect(screen.Scroller.Viewport);
        return screen.Editor.GetVisualDescendants().OfType<ContentControlInTurn>()
            .Any(place => InTheWindow(place) is not null && view.Intersects(new Rect(place.TranslatePoint(default, screen.Scroller)!.Value, place.Bounds.Size)));
    }

    // Scrolls to an end in steps of a third of the view. Each step is a frame: its layout first, then the jobs.
    private static void Sweep(PanelInspectorScreen screen, MadeCards cards, bool isDown)
    {
        var scroller = screen.Scroller;
        var step = scroller.Viewport.Height / 3;
        while (isDown ? scroller.Offset.Y < scroller.Extent.Height - scroller.Viewport.Height - 1 : scroller.Offset.Y > 0)
        {
            scroller.Offset = scroller.Offset.WithY(Math.Max(0, scroller.Offset.Y + (isDown ? step : -step)));
            scroller.UpdateLayout();
            Assert.True(ShowsACardInView(screen), $"The frame at {scroller.Offset.Y} has only empty places.");
            TestServiceProviderFactory.Pump();
            cards.Look();
        }
    }

    [AvaloniaFact]
    public void Scroll_Through100Modulators_KeepsAtMost24CardsOutOfTheWindow()
    {
        var screen = PanelInspectorScreen.Show(windows);
        AddAFilter(screen, 100);
        screen.Window.Height = 1000;
        screen.Select(screen.Rows<FiltersGroup>()[0]);
        var cards = new MadeCards(screen);
        cards.Look();

        Sweep(screen, cards, true);
        AssertTheCardsOutAreInTheLimit(screen, cards);
        // A used card goes to the next modulator, so the 100 modulators need few cards and the way back needs no new one.
        var made = cards.Made;
        Assert.InRange(made, 1, MostCardsOut);

        Sweep(screen, cards, false);
        AssertTheCardsOutAreInTheLimit(screen, cards);
        Assert.Equal(made, cards.Made);
    }

    [AvaloniaFact]
    public void Click_HundredTimesBetweenTwoFiltersWith100Modulators_LeavesOnlyTheCardsNearTheView()
    {
        var screen = PanelInspectorScreen.Show(windows);
        AddAFilter(screen, 100);
        AddAFilter(screen, 100);
        screen.Window.Height = 1000;
        screen.UndoManager.Clear();
        TestServiceProviderFactory.Pump();
        var rows = screen.Rows<FiltersGroup>();
        var cards = new MadeCards(screen);

        for (var click = 0; click < 100; click++)
        {
            screen.Select(rows[click % 2]);
            cards.Look();
            var (alive, near) = (cards.Alive(), CountNearTheView(screen));
            Assert.InRange(near, 1, 8);
            Assert.True(alive <= near, $"After click {click + 1}, {alive} cards live and {near} places are near the view.");
        }
        Assert.True(cards.Made >= 100, $"{cards.Made} cards were made.");
    }

    private static PanelInspectorScreen ShowALayerWithFilters(TestWindows windows, int count)
    {
        var screen = PanelInspectorScreen.Show(windows);
        for (var i = 0; i < count; i++)
            AddAFilter(screen, 5);
        screen.Window.Height = 1000;
        screen.Select(screen.LayerNode);
        return screen;
    }

    [AvaloniaFact]
    public void Scroll_ThroughFiltersWithModulators_CountsTheCardsInsideAFilterInThe24()
    {
        var screen = ShowALayerWithFilters(windows, 20);
        var cards = new MadeCards(screen);
        cards.Look();

        foreach (var isDown in new[] { true, false })
        {
            Sweep(screen, cards, isDown);
            AssertTheCardsOutAreInTheLimit(screen, cards);
        }
        Assert.True(cards.Made >= 120, $"{cards.Made} cards were made.");
    }

    private static bool HasAModulatorInTheWindow(PanelInspectorScreen screen) =>
        screen.Editor.GetVisualDescendants().OfType<ContentControlInTurn>().Any(place => place.Content is LFOModulator && InTheWindow(place) is not null);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ScrollToTheCardOf(PanelInspectorScreen screen, object item) =>
        ScrollTo(screen, PlaceOf(screen, PlacesOf(screen).First(place => ReferenceEquals(place.Content, item))));

    private static void SetOpen(object filter, bool isOpen) => filter.GetType().GetProperty("IsExpanded")!.SetValue(filter, isOpen);

    [AvaloniaFact]
    public void Close_FiltersWithTheirModulatorsInView_CountsTheCardsInsideThemInThe24()
    {
        var screen = ShowALayerWithFilters(windows, 20);
        var filters = screen.Layer.TextureModifierManager.ManagerData.Items.ToList();
        var cards = new MadeCards(screen);

        foreach (var isOpen in new[] { false, true, false })
        {
            foreach (var filter in filters)
            {
                ScrollToTheCardOf(screen, filter);
                cards.Look();
                SetOpen(filter, isOpen);
                screen.Window.Settle();
                cards.Look();
            }

            if (!isOpen)
            {
                AnimationFrames.RunUntil(() => !HasAModulatorInTheWindow(screen));
                Assert.False(HasAModulatorInTheWindow(screen));
            }

            AssertTheCardsOutAreInTheLimit(screen, cards);
        }
    }

    [AvaloniaFact]
    public void Open_AFilterAgain_ShowsTheSameCardsOfItsModulators()
    {
        var screen = ShowALayerWithFilters(windows, 20);
        var filter = screen.Layer.TextureModifierManager.ManagerData.Items[0];
        // The header of the filter stays in view, so the filter does not leave.
        ScrollTo(screen, 0);
        var place = PlacesOf(screen).First(place => place.Content is LFOModulator);
        var card = InTheWindow(place);
        Assert.NotNull(card);

        for (var call = 0; call < 2; call++)
        {
            SetOpen(filter, false);
            AnimationFrames.RunUntil(() => InTheWindow(place) is null);
            Assert.Null(InTheWindow(place));
            Assert.Same(card, CardBodies.BodyMadeIn(place));

            SetOpen(filter, true);
            AnimationFrames.RunUntil(() => InTheWindow(place) is not null);
            Assert.Same(card, InTheWindow(place));
        }
    }

    // The body of the inspector keeps the last section of the item before until its next layout (PanelSectionBody), and some cards with it.
    [AvaloniaFact]
    public void Inspect_NothingThenAnotherItemAfterAScroll_LetsTheCardsLeaveTheMemory()
    {
        var screen = ShowALayerWithFilters(windows, 8);
        var cards = new MadeCards(screen);
        cards.Look();
        Sweep(screen, cards, true);
        Sweep(screen, cards, false);

        screen.Tree.Selection.SelectedNode = null;
        screen.Tree.Inspector.Inspect(null);
        TestServiceProviderFactory.Pump();

        Assert.True(cards.Made > MostCardsOut);
        Assert.InRange(cards.Alive(), 0, MostCardsOut);

        screen.Select(screen.Rows<CamerasGroup>()[0]);
        Assert.Equal(0, cards.Alive());
    }
}
