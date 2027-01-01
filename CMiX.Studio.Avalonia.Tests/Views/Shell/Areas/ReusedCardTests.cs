// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using CMiX.Core.Colors;
using CMiX.Core.Compositing;
using CMiX.Core.Curves;
using CMiX.Core.Entities;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Editing;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Presets;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.ColorRamp;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Steps;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Popups.Frames;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Camera = CMiX.Core.Rendering.Cameras.Camera;
using Color = Avalonia.Media.Color;
using ColorPaletteModifier = CMiX.Core.Modulation.Modifiers.ColorPaletteModifier;
using CoreCurve = CMiX.Core.Curves.Curve;
using CoreCurvePoint = CMiX.Core.Curves.CurvePoint;
using CoreCurvePointShape = CMiX.Core.Curves.CurvePointShape;
using CoreRampStop = CMiX.Core.Colors.RampStop;
using CurveModulator = CMiX.Core.Modulation.Modulators.CurveModulator;
using Entity = CMiX.Core.Entities.Entity;
using GradientMap = CMiX.Core.Texturing.Filters.GradientMap;
using LFOModulator = CMiX.Core.Modulation.Modulators.LFOModulator;
using LightEntity = CMiX.Core.Rendering.Lights.LightEntity;
using SplitModifier = CMiX.Core.Modulation.Modifiers.SplitModifier;
using StepModulator = CMiX.Core.Modulation.Modulators.StepModulator;
using TextEntity = CMiX.Core.Entities.TextEntity;
using Wave = CMiX.Core.Texturing.Filters.Wave;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Areas;

// In a list with more than 24 items, a card that is out of the window goes to another item of its type. It is then as a new card of that item.
public class ReusedCardTests : IDisposable
{
    // One more than the cards that stay out of the window.
    private const int LongList = 25;

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static List<ContentControlNearView> PlacesOf(PanelInspectorScreen screen) => CardPlaces.PlacesIn(screen.Editor);

    private static ContentControlNearView PlaceFor(PanelInspectorScreen screen, object item) =>
        PlacesOf(screen).First(place => ReferenceEquals(place.Content, item));

    private static bool IsInTheWindow(ContentControlNearView place) => CardPlaces.CardInTheWindow(place) is not null;

    private static void ScrollTo(PanelInspectorScreen screen, double place)
    {
        var end = screen.Scroller.Extent.Height - screen.Scroller.Viewport.Height;
        screen.Scroller.Offset = new Vector(0, Math.Clamp(place, 0, Math.Max(0, end)));
        TestServiceProviderFactory.Pump();
    }

    // The heights of the places on the way can change, so the second scroll corrects the first one.
    private static ContentControlNearView ScrollToTheCardOf(PanelInspectorScreen screen, object item)
    {
        var place = PlaceFor(screen, item);
        for (var call = 0; call < 2; call++)
            ScrollTo(screen, place.TranslatePoint(default, (Visual)screen.Scroller.Content!)!.Value.Y);
        Assert.True(IsInTheWindow(place));
        return place;
    }

    // ---- what a card shows

    private static List<string> ShownBy(Control view) =>
        view.GetSelfAndVisualDescendants().OfType<Control>().Where(control => control.IsEffectivelyVisible).Select(ShownValueOf).OfType<string>().ToList();

    private static string? ShownValueOf(Control control) => control switch
    {
        DragValue drag => $"drag {drag.Value}",
        RangeBase range => $"range {range.Value}",
        ToggleButton toggle => $"toggle {toggle.IsChecked}",
        SelectingItemsControl list => $"list {list.SelectedIndex}",
        TextBlock text => $"text {text.Text}",
        _ => null
    };

    private sealed record Picture(List<string> Values, PixelSize Size, byte[] Pixels);

    private static Picture PictureOf(Control view)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        TestServiceProviderFactory.Pump();
        var size = new PixelSize((int)Math.Ceiling(view.Bounds.Width), (int)Math.Ceiling(view.Bounds.Height));
        using var bitmap = new RenderTargetBitmap(size);
        bitmap.Render(view);
        var pixels = new byte[size.Width * size.Height * 4];
        var handle = System.Runtime.InteropServices.GCHandle.Alloc(pixels, System.Runtime.InteropServices.GCHandleType.Pinned);
        try
        {
            bitmap.CopyPixels(new PixelRect(size), handle.AddrOfPinnedObject(), pixels.Length, size.Width * 4);
        }
        finally
        {
            handle.Free();
        }
        return new Picture(ShownBy(view), size, pixels);
    }

    private static void AssertSame(Picture expected, Picture actual, string what)
    {
        Assert.True(expected.Values.SequenceEqual(actual.Values),
            $"{what} shows other values: {string.Join(" | ", expected.Values.Except(actual.Values).Take(5))} / {string.Join(" | ", actual.Values.Except(expected.Values).Take(5))}");
        Assert.True(expected.Size == actual.Size, $"{what} has the size {actual.Size}, a new card has {expected.Size}.");
        var different = Enumerable.Range(0, expected.Pixels.Length / 4).Count(pixel => !expected.Pixels.AsSpan(pixel * 4, 4).SequenceEqual(actual.Pixels.AsSpan(pixel * 4, 4)));
        Assert.True(different == 0, $"{what} has {different} other pixels than a new card.");
    }

    // ---- the values of an item

    private enum NewValues { Other, Lowest, Highest }

    private static IEnumerable<object> ValuesIn(object owner, int depth)
    {
        foreach (var property in owner.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetIndexParameters().Length > 0 || property.Name is "Hidden" or "Name" || property.GetValue(owner) is not IControl value)
                continue;

            if (NewValueOf(value, NewValues.Other) is not null)
                yield return value;
            else if (depth > 0 && value is not PrefabManager)
                foreach (var inner in ValuesIn(value, depth - 1))
                    yield return inner;
        }
    }

    private static object? NewValueOf(object value, NewValues kind) => value switch
    {
        GenericValue<float> number => NumberFor(number.Value, kind),
        GenericValue<double> number => (double)NumberFor((float)number.Value, kind),
        GenericValue<int> number => kind switch { NewValues.Other => number.Value + 1, NewValues.Lowest => 1, _ => 64 },
        GenericValue<bool> flag => kind == NewValues.Other ? !flag.Value : kind == NewValues.Highest,
        GenericValue<string> text when Color.TryParse(text.Value, out _) => kind switch { NewValues.Other => "#80336699", NewValues.Lowest => "#00000000", _ => "#FFFFFFFF" },
        GenericValue<string> text => kind == NewValues.Lowest ? "" : text.Value + "new",
        GenericValue<CoreCurve> => CurveFor(kind),
        GenericValue<StepPattern> => PatternFor(kind),
        GenericValue<Ramp> => RampFor(kind),
        _ => ChoiceFor(value.GetType().GetProperty("Value")?.GetValue(value), kind)
    };

    private static float NumberFor(float now, NewValues kind) => kind switch
    {
        NewValues.Other => now == 0.25f ? 0.5f : 0.25f,
        NewValues.Lowest => -1000f,
        _ => 1000f
    };

    private static object? ChoiceFor(object? now, NewValues kind)
    {
        if (now is not Enum)
            return null;

        var all = Enum.GetValues(now.GetType()).Cast<object>().ToList();
        return kind switch
        {
            NewValues.Other => all[(all.IndexOf(now) + 1) % all.Count],
            NewValues.Lowest => all[0],
            _ => all[^1]
        };
    }

    private static CoreCurve CurveFor(NewValues kind)
    {
        var (middle, height) = kind switch { NewValues.Other => (0.3f, 0.9f), NewValues.Lowest => (0.5f, 0f), _ => (0.7f, 1f) };
        return new CoreCurve(
        [
            new CoreCurvePoint(0f, 1f - height, CoreCurvePointShape.Smooth, 0f),
            new CoreCurvePoint(middle, height, CoreCurvePointShape.Corner, 0f),
            new CoreCurvePoint(1f, 0.4f, CoreCurvePointShape.Smooth, 0f)
        ]);
    }

    private static StepPattern PatternFor(NewValues kind) => new(Enumerable.Range(0, StepPattern.ValueCount).Select(index => kind switch
    {
        NewValues.Other => index * 7 % 10 / 10f,
        NewValues.Lowest => 0f,
        _ => 1f
    }).ToList());

    private static Ramp RampFor(NewValues kind) => kind switch
    {
        NewValues.Other => new Ramp([new CoreRampStop(0f, "#FFFF0000"), new CoreRampStop(0.4f, "#FF00FF00"), new CoreRampStop(1f, "#FF0000FF")]),
        NewValues.Lowest => new Ramp([new CoreRampStop(0f, "#FF000000"), new CoreRampStop(0f, "#FF112233")]),
        _ => new Ramp([new CoreRampStop(1f, "#FFFFFFFF"), new CoreRampStop(1f, "#FF445566")])
    };

    // Gives the item other values. The value of a Redis modulator is its address.
    private static void Change(object item, NewValues kind)
    {
        if (item is RedisModulatorBase redis)
        {
            redis.Registry.AddressManager.Edits.AddItem(typeof(RedisAddress));
            redis.SelectedAddress = (RedisAddress)redis.Registry.AddressManager.ManagerData.Items[^1];
        }

        foreach (var value in ValuesIn(item, 3).ToList())
            value.GetType().GetProperty("Value")!.SetValue(value, NewValueOf(value, kind));

        // The length of a beat modulator is two to the power of the index, and the user can go from -4 to 4.
        if (item is IBeatModulator beat)
            beat.BeatIndex.Value = kind switch { NewValues.Other => 1, NewValues.Lowest => -4, _ => 4 };
    }

    // The sliders of the card put a value that is out of their range on its limit, so the item gets the lowest and the highest value that a user can give.
    private static void ChangeInItsCard(PanelInspectorScreen screen, object item, NewValues kind)
    {
        ScrollToTheCardOf(screen, item);
        foreach (var step in new[] { NewValues.Highest, NewValues.Lowest, NewValues.Highest, kind })
        {
            Change(item, step);
            TestServiceProviderFactory.Pump();
        }
    }

    // The sections of a view keep their open state in the item.
    private static void OpenTheSections(object item)
    {
        foreach (var property in item.GetType().GetProperties().Where(property => property.Name.EndsWith("IsExpanded", StringComparison.Ordinal) && property.PropertyType == typeof(bool)))
            property.SetValue(item, true);
    }

    // ---- every type

    // Sees the data of each part of a card. A part that has data now sees no empty item while the card goes to another item.
    private sealed class DataRecord
    {
        private readonly List<StyledElement> parts;
        private readonly HashSet<StyledElement> lostItsData = [];
        private readonly List<string> sawTheList = [];
        private readonly object? dataOfTheList;

        public DataRecord(Card card)
        {
            dataOfTheList = ((Control)card.Parent!).DataContext;
            Assert.NotNull(dataOfTheList);
            parts = card.GetVisualDescendants().Concat(card.GetLogicalDescendants()).OfType<StyledElement>().Prepend(card).Distinct().ToList();
            foreach (var part in parts)
                part.PropertyChanged += OnPropertyChanged;
        }

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property != StyledElement.DataContextProperty)
                return;

            if (e.NewValue is null && !HasDataOfItsOwn((StyledElement)sender!))
                lostItsData.Add((StyledElement)sender!);
            if (ReferenceEquals(e.NewValue, dataOfTheList))
                sawTheList.Add(sender!.ToString()!);
        }

        // A ContentPresenter gives its content as data, as the choice of a ComboBox. The dropdown of SelectorPreset has the presets, which it makes again each time it comes into the window.
        private static bool HasDataOfItsOwn(StyledElement part) =>
            part is ContentPresenter || part is not SelectorPreset && part is Visual visual && visual.GetVisualAncestors().OfType<SelectorPreset>().Any()
            || part is not SelectorPreset && part is ILogical logical && logical.GetLogicalAncestors().OfType<SelectorPreset>().Any();

        // A part that has no data at the end has none for this item.
        public void AssertNoPartSawAnEmptyItemOrTheList(string what)
        {
            foreach (var part in parts)
                part.PropertyChanged -= OnPropertyChanged;
            var empty = lostItsData.Where(part => part.DataContext is not null).Select(part => $"{part.GetType().Name} {part.Name} of {part.TemplatedParent} with {part.DataContext}").ToList();
            Assert.True(empty.Count == 0, $"{what}: these parts saw an empty item: {string.Join(", ", empty)}");
            Assert.True(sawTheList.Count == 0, $"{what}: these parts saw the item of the list: {string.Join(", ", sawTheList)}");
        }
    }

    // The items that each card had, the last one at the end.
    private sealed class CardHistory(PanelInspectorScreen screen)
    {
        private readonly Dictionary<Card, List<object>> items = [];

        public void Look()
        {
            foreach (var card in CardPlaces.CardsIn(screen.Editor))
            {
                if (!items.TryGetValue(card, out var had))
                    items[card] = had = [];
                had.Remove(card.DataContext!);
                had.Add(card.DataContext!);
            }
        }

        // Null when the card never had another item.
        public object? ItemBefore(Card card) => items[card].LastOrDefault(item => item != card.DataContext);
    }

    private static void GoThrough(PanelInspectorScreen screen, CardHistory history)
    {
        foreach (var place in new[] { 0, double.MaxValue, screen.Scroller.Extent.Height / 2, 0 })
        {
            ScrollTo(screen, place);
            history.Look();
        }
    }

    // The first stops can make the card of this item new. Places with no card take it then, one after the other.
    private static Card ScrollToAUsedCardOf(PanelInspectorScreen screen, CardHistory history, object item)
    {
        for (var call = 0; ; call++)
        {
            var records = CardPlaces.CardsIn(screen.Editor).Select(card => new DataRecord(card)).ToList();
            var card = ScrollToTheCardOf(screen, item).Card!;
            history.Look();
            foreach (var record in records)
                record.AssertNoPartSawAnEmptyItemOrTheList(item.GetType().Name);
            if (history.ItemBefore(card) is not null || call == 5)
                return card;

            foreach (var place in PlacesOf(screen).Where(place => place.Card is null))
            {
                ScrollToTheCardOf(screen, place.Content!);
                history.Look();
                if (PlaceFor(screen, item).Card != card)
                    break;
            }
        }
    }

    private static string ProjectTextOf(PanelInspectorScreen screen) =>
        JsonSerializer.Serialize((ProjectModel)screen.ViewModel.Project.ToModel(), new JsonSerializerOptions(ProjectSerializer.Options) { WriteIndented = true });

    private static void AssertSameProject(string before, string now, string what)
    {
        var (old, lines) = (before.Split('\n'), now.Split('\n'));
        var changed = old.Zip(lines).Where(pair => pair.First != pair.Second && !pair.First.Contains("SelectedIndex")).Take(5).ToList();
        Assert.True(old.Length == lines.Length && changed.Count == 0, $"{what}: the scroll changed the project: {string.Join(" | ", changed)}");
    }

    // The list holds items of one type. The cards of a short list are new, so they give the pictures. The same items in a long list get used cards.
    private static void CheckType(PanelInspectorScreen screen, TreeNode node, PrefabManager list, Type type)
    {
        list.ClearItems();
        for (var i = 0; i < 24; i++)
            list.Edits.AddItem(type);
        var items = list.ManagerData.Items;
        IControl[] changed = [items[5], items[11], items[17], items[22]];
        foreach (var item in changed.Take(3))
            OpenTheSections(item);
        screen.Select(node);
        ChangeInItsCard(screen, changed[0], NewValues.Other);
        ChangeInItsCard(screen, changed[1], NewValues.Lowest);
        ChangeInItsCard(screen, changed[2], NewValues.Highest);
        var cardsOfTheChange = changed.Select(item => PlaceFor(screen, item).Card).ToList();
        screen.Tree.Inspector.Inspect(null);
        TestServiceProviderFactory.Pump();
        screen.Select(node);
        var ofNewCards = changed.Select(item => PictureOf(ScrollToTheCardOf(screen, item).Card!)).ToList();
        Assert.Equal(changed.Length, changed.Select(item => PlaceFor(screen, item).Card).Except(cardsOfTheChange).Count());

        // Low cards need more items: the list is 12 times as high as the window, so its cards go from item to item.
        var heightOfAnItem = screen.Scroller.Extent.Height / items.Count;
        var count = Math.Max(LongList, (int)Math.Ceiling(12 * screen.Scroller.Viewport.Height / heightOfAnItem));
        screen.Tree.Inspector.Inspect(null);
        while (items.Count < count)
            list.Edits.AddItem(type);
        TestServiceProviderFactory.Pump();
        screen.Select(node);
        var history = new CardHistory(screen);
        GoThrough(screen, history);
        screen.UndoManager.Clear();
        var before = ProjectTextOf(screen);

        object? itemBefore = null;
        for (var i = 0; i < changed.Length; i++)
        {
            var used = ScrollToAUsedCardOf(screen, history, changed[i]);

            itemBefore = history.ItemBefore(used);
            Assert.True(itemBefore is not null, $"{type.Name}: the card of item {i} had no other item before.");
            Assert.Same(changed[i], used.DataContext);
            AssertSame(ofNewCards[i], PictureOf(used), $"{type.Name}: the used card of item {i}");
            ScrollTo(screen, 0);
            history.Look();
        }

        AssertSameProject(before, ProjectTextOf(screen), type.Name);
        Assert.Equal(0, screen.UndoManager.StepCount);

        var last = ScrollToTheCardOf(screen, changed[^1]).Card!;
        Change(itemBefore!, NewValues.Other);
        TestServiceProviderFactory.Pump();
        AssertSame(ofNewCards[^1], PictureOf(last), $"{type.Name}: the card after a change of its item before");
    }

    [AvaloniaTheory]
    [InlineData(0, 12)]
    [InlineData(1, 11)]
    [InlineData(2, 11)]
    [InlineData(3, 11)]
    [InlineData(4, 11)]
    [InlineData(5, 11)]
    public void Scroll_ALongListOfEachFilter_ShowsUsedCardsAsNewOnes(int part, int count)
    {
        var types = AddableTypes.ForInterface(typeof(ITextureFilter)).Where((_, index) => index % 6 == part).ToList();
        Assert.Equal(count, types.Count);
        var screen = ShowAScreen();

        foreach (var type in types)
            CheckType(screen, screen.LayerNode, screen.Layer.TextureModifierManager, type);
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Scroll_ALongListOfEachModulator_ShowsUsedCardsAsNewOnes(int part)
    {
        var types = AddableTypes.ForInterface(typeof(IModulator)).Where((_, index) => index % 3 == part).ToList();
        Assert.Equal(4, types.Count);
        var screen = ShowAScreen();
        var modulators = AddAFilter(screen).ModulatorManager;

        foreach (var type in types)
            CheckType(screen, screen.Rows<FiltersGroup>()[0], modulators, type);
    }

    [AvaloniaTheory]
    [InlineData(0, 10)]
    [InlineData(1, 9)]
    public void Scroll_ALongListOfEachModifier_ShowsUsedCardsAsNewOnes(int half, int count)
    {
        var types = AddableTypes.AllModifiers().Where(type => !CardItems.IsFilter(type)).Where((_, index) => index % 2 == half).ToList();
        Assert.Equal(count, types.Count);
        var screen = ShowAScreen();

        foreach (var type in types)
        {
            var node = OwnerOf(screen, type);
            CheckType(screen, node, ((IModifiable)node.Item!).ModifierManager, type);
        }
    }

    private static TreeNode OwnerOf(PanelInspectorScreen screen, Type modifier)
    {
        Type[] owners = [screen.Layer.GetType(), typeof(Entity), typeof(TextEntity), typeof(Camera), typeof(LightEntity)];
        var owner = owners.First(type => ListRules.CanHold(type, modifier));
        return WithChildren(screen.LayerNode).First(node => node.Item?.GetType() == owner);
    }

    private static IEnumerable<TreeNode> WithChildren(TreeNode node) => node.Children.SelectMany(WithChildren).Prepend(node);

    private PanelInspectorScreen ShowAScreen()
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.Window.Height = 500;
        return screen;
    }

    private static IModulatable AddAFilter(PanelInspectorScreen screen)
    {
        screen.Layer.TextureModifierManager.Edits.AddItem(typeof(Wave));
        return (IModulatable)screen.Layer.TextureModifierManager.ManagerData.Items[^1];
    }

    // ---- the state that only a view holds

    private sealed record LongListOfOneType(PanelInspectorScreen Screen, PrefabManager Manager, IReadOnlyList<IControl> Items);

    private LongListOfOneType ShowALongListOf(Type type) => ShowAListOf(type, LongList);

    private LongListOfOneType ShowAListOf(Type type, int count)
    {
        var screen = ShowAScreen();
        var node = screen.LayerNode;
        var list = screen.Layer.TextureModifierManager;
        if (typeof(IModulator).IsAssignableFrom(type))
        {
            list = AddAFilter(screen).ModulatorManager;
            node = screen.Rows<FiltersGroup>()[0];
        }
        else if (!CardItems.IsFilter(type))
        {
            node = OwnerOf(screen, type);
            list = ((IModifiable)node.Item!).ModifierManager;
        }

        for (var i = 0; i < count; i++)
            list.Edits.AddItem(type);
        foreach (var item in list.ManagerData.Items)
            OpenTheSections(item);
        screen.Select(node);
        ScrollToTheCardOf(screen, list.ManagerData.Items[0]);
        screen.Window.Settle();
        return new LongListOfOneType(screen, list, list.ManagerData.Items);
    }

    // Scrolls down until the card shows another item, and gives the place that took it.
    private static ContentControlNearView GoToTheNextItemOf(LongListOfOneType shown, Card card)
    {
        foreach (var item in shown.Items.Skip(1))
        {
            var place = ScrollToTheCardOf(shown.Screen, item);
            if (place.Card == card)
                return place;
        }

        Assert.Fail("No other item got the card.");
        return null!;
    }

    private static T Part<T>(Visual root) where T : Visual => root.GetVisualDescendants().OfType<T>().First(part => part.IsEffectivelyVisible);

    private static TEdit EditorIn<TControl, TEdit>(Card card, Func<object, TEdit> editorOf) where TControl : Control =>
        editorOf(Part<TControl>(card).DataContext!);

    private static CurveEdit CurveIn(Card card) => EditorIn<EditorCurve, CurveEdit>(card, sync => ((CurveEditSync)sync).Editor);

    private static StepsEdit StepsIn(Card card) => EditorIn<EditorSteps, StepsEdit>(card, sync => ((StepsEditSync)sync).Editor);

    private static RampEdit RampIn(Card card) => EditorIn<EditorRamp, RampEdit>(card, sync => ((RampEditSync)sync).Editor);

    private static TextBox TextIn(Card card) => Part<TextBox>(Part<TextBoxResizable>(card));

    private static ScrollViewer ListScrollerIn(Card card) => Part<ScrollViewer>(Part<ListBoxCMiX>(card));

    private static Type TypeFor(string state) => state switch
    {
        "curve points" => typeof(CurveModulator),
        "step" => typeof(StepModulator),
        "ramp stop" => typeof(GradientMap),
        "text height" => typeof(SplitModifier),
        "scroll of a list" or "list height" => typeof(ColorPaletteModifier),
        _ => typeof(LFOModulator)
    };

    private static void SetTheState(string state, LongListOfOneType shown, Card card)
    {
        switch (state)
        {
            case "curve points":
                CurveIn(card).Select(0);
                CurveIn(card).SelectAlso(1);
                break;
            case "step":
                StepsIn(card).Select(5);
                break;
            case "ramp stop":
                RampIn(card).Select(0);
                break;
            case "text height":
                TextIn(card).Height = 150;
                break;
            case "scroll of a list":
                ListScrollerIn(card).Offset = new Vector(0, 30);
                TestServiceProviderFactory.Pump();
                Assert.True(ListScrollerIn(card).Offset.Y > 0);
                break;
            case "list height":
                Part<ListBoxCMiX>(card).ShownItemCount = 9;
                break;
            case "typed text":
                var number = Part<DragValue>(card);
                number.IsEditing = true;
                TestServiceProviderFactory.Pump();
                Part<TextBox>(number).Focus();
                shown.Screen.Window.KeyTextInput("77");
                break;
        }

        shown.Screen.Window.Settle();
    }

    private static void PrepareTheItems(LongListOfOneType shown)
    {
        foreach (var item in shown.Items)
        {
            if (item is SplitModifier split)
                split.Type.Value = SplitType.Separator;
            if (item is ColorPaletteModifier palette)
                for (var i = 0; i < 12; i++)
                    palette.ColorManager.Edits.AddItem(typeof(CMiX.Core.Colors.Color));
        }

        shown.Screen.UndoManager.Clear();
        shown.Screen.Window.Settle();
    }

    [AvaloniaTheory]
    [InlineData("curve points")]
    [InlineData("step")]
    [InlineData("ramp stop")]
    [InlineData("typed text")]
    [InlineData("text height")]
    [InlineData("scroll of a list")]
    [InlineData("list height")]
    public void Scroll_ACardWithAStateOfItsView_GivesNothingOfItToTheNextItem(string state)
    {
        var shown = ShowALongListOf(TypeFor(state));
        PrepareTheItems(shown);
        var card = ScrollToTheCardOf(shown.Screen, shown.Items[0]).Card!;
        var asNew = PictureOf((Control)card.Content!);

        SetTheState(state, shown, card);
        var isSelection = state is "curve points" or "step" or "ramp stop";
        var selection = isSelection ? SelectionIn(state, card) : [];
        Assert.False(asNew.Pixels.SequenceEqual(PictureOf((Control)card.Content!).Pixels), "The card does not show the state.");
        // The card stays while it has the focus.
        PlacesOf(shown.Screen)[^1].ShowNow()!.Focus();
        TestServiceProviderFactory.Pump();
        var project = ProjectStateHash.ComputeWithoutSelection(shown.Screen.ViewModel.Project);
        var steps = shown.Screen.UndoManager.StepCount;

        var place = GoToTheNextItemOf(shown, card);

        Assert.NotSame(shown.Items[0], place.Content);
        AssertSame(asNew, PictureOf((Control)card.Content!), $"The card after the state \"{state}\"");
        if (state == "typed text")
            AssertUndoGivesNoTypedText(card);
        if (isSelection)
            Assert.Equal(selection, SelectionIn(state, ScrollToTheCardOf(shown.Screen, shown.Items[0]).Card!));
        Assert.Equal(project, ProjectStateHash.ComputeWithoutSelection(shown.Screen.ViewModel.Project));
        Assert.Equal(steps, shown.Screen.UndoManager.StepCount);
    }

    // ---- the selection in an editor stays with its value

    private static List<int> SelectionIn(string state, Card card) => state switch
    {
        "curve points" => [.. CurveIn(card).Selection],
        "step" => [StepsIn(card).ActiveIndex],
        _ => [RampIn(card).ActiveIndex]
    };

    // The selection of an editor that is new.
    private static List<int> NoSelection(string state) => state switch
    {
        "curve points" => [],
        "step" => [0],
        _ => [1]
    };

    // Another selection for each number. The points of a curve are selected from the right to the left.
    private static List<int> SelectIn(string state, Card card, int number)
    {
        switch (state)
        {
            case "curve points":
                CurveIn(card).Select(2 - number);
                CurveIn(card).SelectAlso(1 - number);
                return [2 - number, 1 - number];
            case "step":
                StepsIn(card).Select(5 + number);
                return [5 + number];
            default:
                RampIn(card).Select(2 * number);
                return [2 * number];
        }
    }

    // Each curve and each ramp has three points.
    private static void GiveThreePoints(LongListOfOneType shown)
    {
        foreach (var value in shown.Items.SelectMany(item => ValuesIn(item, 3)).Where(value => value is GenericValue<CoreCurve> or GenericValue<Ramp>).ToList())
            value.GetType().GetProperty("Value")!.SetValue(value, NewValueOf(value, NewValues.Other));
        shown.Screen.UndoManager.Clear();
        shown.Screen.Window.Settle();
    }

    private static void ChangeTheNumberOfPoints(IControl item)
    {
        switch (item)
        {
            case CurveModulator curve:
                curve.Curve.Value = CoreCurve.Identity();
                break;
            case StepModulator steps:
                steps.StepCount.Value = 12;
                break;
            case GradientMap map:
                map.Ramp.Value = Ramp.Default();
                break;
        }
    }

    [AvaloniaTheory]
    [InlineData("curve points", 100)]
    [InlineData("curve points", LongList - 1)]
    [InlineData("step", LongList)]
    [InlineData("ramp stop", LongList)]
    public void Scroll_ACardAwayAndBack_KeepsTheSelectionOfEachEditor(string state, int count)
    {
        var shown = ShowAListOf(TypeFor(state), count);
        GiveThreePoints(shown);
        var project = ProjectStateHash.ComputeWithoutSelection(shown.Screen.ViewModel.Project);
        var first = ScrollToTheCardOf(shown.Screen, shown.Items[0]).Card!;
        var ofTheFirst = SelectIn(state, first, 0);

        var last = ScrollToTheCardOf(shown.Screen, shown.Items[^1]).Card!;
        Assert.Equal(NoSelection(state), SelectionIn(state, last));
        var ofTheLast = SelectIn(state, last, 1);
        // The cards go to other items on the way.
        var cards = new HashSet<Card>();
        foreach (var item in shown.Items.Skip(1).SkipLast(1))
        {
            var card = ScrollToTheCardOf(shown.Screen, item).Card!;
            Assert.Equal(NoSelection(state), SelectionIn(state, card));
            cards.Add(card);
        }

        var firstAgain = ScrollToTheCardOf(shown.Screen, shown.Items[0]).Card!;
        Assert.Equal(count >= LongList, cards.Contains(first));
        if (count == 100)
            Assert.NotSame(first, firstAgain);
        Assert.Equal(ofTheFirst, SelectionIn(state, firstAgain));
        Assert.Equal(ofTheLast, SelectionIn(state, ScrollToTheCardOf(shown.Screen, shown.Items[^1]).Card!));
        Assert.Equal(project, ProjectStateHash.ComputeWithoutSelection(shown.Screen.ViewModel.Project));
        Assert.Equal(0, shown.Screen.UndoManager.StepCount);
    }

    [AvaloniaFact]
    public void Click_AnotherModulator_KeepsTheSelectedPointsAndGivesItTheKeys()
    {
        var shown = ShowALongListOf(typeof(CurveModulator));
        GiveThreePoints(shown);
        var window = shown.Screen.Window;
        var card = ScrollToTheCardOf(shown.Screen, shown.Items[0]).Card!;
        Part<EditorCurve>(card).Focus();
        var selection = SelectIn("curve points", card, 0);

        var other = PlaceFor(shown.Screen, shown.Items[1]).ShowNow()!;
        other.BringIntoView();
        window.Settle();
        window.Click(other);

        Assert.Equal(selection, SelectionIn("curve points", card));
        Assert.Same(shown.Items[1], ((Control)window.FocusManager!.GetFocusedElement()!).DataContext);
        ScrollTo(shown.Screen, double.MaxValue);
        Assert.Equal(selection, SelectionIn("curve points", ScrollToTheCardOf(shown.Screen, shown.Items[0]).Card!));
    }

    [AvaloniaTheory]
    [InlineData("curve points", false)]
    [InlineData("step", false)]
    [InlineData("ramp stop", false)]
    [InlineData("curve points", true)]
    [InlineData("step", true)]
    [InlineData("ramp stop", true)]
    public void Inspect_AnotherItemThenBack_KeepsTheSelectionOnlyWithTheSameNumberOfPoints(string state, bool numberChanges)
    {
        var shown = ShowAListOf(TypeFor(state), 2);
        GiveThreePoints(shown);
        var node = shown.Screen.Tree.Selection.SelectedNode!;
        var card = ScrollToTheCardOf(shown.Screen, shown.Items[0]).Card!;
        var selection = SelectIn(state, card, 0);

        shown.Screen.Select(shown.Screen.Rows<CamerasGroup>()[0]);
        if (numberChanges)
            ChangeTheNumberOfPoints(shown.Items[0]);
        shown.Screen.Select(node);

        var newCard = ScrollToTheCardOf(shown.Screen, shown.Items[0]).Card!;
        Assert.NotSame(card, newCard);
        Assert.Equal(numberChanges ? NoSelection(state) : selection, SelectionIn(state, newCard));
    }

    [AvaloniaFact]
    public void Click_AnotherChannelOfTheColorCurves_ShowsTheSelectionOfEachCurve()
    {
        var shown = ShowAListOf(typeof(ColorCurves), 1);
        GiveThreePoints(shown);
        var curves = (ColorCurves)shown.Items[0];
        var card = ScrollToTheCardOf(shown.Screen, curves).Card!;
        var first = curves.Channel;
        var selection = SelectIn("curve points", card, 0);

        curves.Channel = ColorCurvesChannel.Blue;
        TestServiceProviderFactory.Pump();
        Assert.NotEqual(first, curves.Channel);
        Assert.Empty(CurveIn(card).Selection);
        var ofBlue = SelectIn("curve points", card, 1);

        curves.Channel = first;
        TestServiceProviderFactory.Pump();
        Assert.Equal(selection, SelectionIn("curve points", card));
        curves.Channel = ColorCurvesChannel.Blue;
        TestServiceProviderFactory.Pump();
        Assert.Equal(ofBlue, SelectionIn("curve points", card));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<WeakReference> SelectInACurveThenCloseTheProject(TreeMainScreen main)
    {
        main.Layer(0).TextureModifierManager.Edits.AddItem(typeof(Wave));
        var modulators = ((IModulatable)main.Layer(0).TextureModifierManager.ManagerData.Items[0]).ModulatorManager;
        modulators.Edits.AddItem(typeof(CurveModulator));
        var modulator = (CurveModulator)modulators.ManagerData.Items[0];
        TestServiceProviderFactory.ShowChoice(main.Window, PanelChoice.Inspector, PanelSidePosition.Right);
        var node = main.LayerNode(0).Rows<FiltersGroup>()[0];
        main.Tree.Selection.SelectedNode = node;
        main.Tree.Inspector.Inspect(node);
        TestServiceProviderFactory.Pump();
        var sync = (CurveEditSync)Part<EditorCurve>(main.Window).DataContext!;
        var project = ProjectStateHash.Compute(main.ViewModel.Project);
        sync.Editor.Select(1);
        // The file holds no selection of an editor.
        Assert.Equal(project, ProjectStateHash.Compute(main.ViewModel.Project));

        main.Provider.GetRequiredService<FakeUnsavedChangesPrompt>().Answer = UnsavedChangesChoice.DontSave;
        main.ViewModel.ProjectFile.NewProjectCommand.Execute(null);
        TestServiceProviderFactory.Pump();
        Assert.Empty(main.ViewModel.Project.CompositionManager.ManagerData.Items);
        return [new(modulator), new(modulator.Curve), new(sync)];
    }

    [AvaloniaFact]
    public void NewProject_AfterASelectionInACurve_LetsTheCurveLeaveTheMemory()
    {
        var main = TreeMainScreen.Show(windows, layers: 1);

        var references = SelectInACurveThenCloseTheProject(main);
        for (var i = 0; i < 4; i++)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            TestServiceProviderFactory.Pump();
            GarbageCollection.Collect();
        }

        Assert.Equal([false, false, false], references.Select(reference => reference.IsAlive));
    }

    // Ctrl+Z in the field of the used card gives no text that the user typed for the item before.
    private static void AssertUndoGivesNoTypedText(Card card)
    {
        var number = Part<DragValue>(card);
        number.IsEditing = true;
        TestServiceProviderFactory.Pump();
        var box = Part<TextBox>(number);
        for (var i = 0; i < 5; i++)
        {
            box.Undo();
            Assert.DoesNotContain("77", box.Text ?? "");
        }
        number.IsEditing = false;
        TestServiceProviderFactory.Pump();
    }

    // The pointer stays at its place on the screen while a jump of the scroll takes the card away.
    [AvaloniaFact]
    public void Scroll_ACardUnderThePointerAway_EndsTheHoverOfItsItem()
    {
        var shown = ShowALongListOf(typeof(LFOModulator));
        var window = shown.Screen.Window;
        var card = PlaceFor(shown.Screen, shown.Items[0]).Card!;
        window.Hover((Control)card.HeaderToggle!);
        Assert.Equal([shown.Items[0]], HoveredOf(shown));

        var place = GoToTheNextItemOf(shown, card);
        window.Settle();

        Assert.False(((IModulator)shown.Items[0]).IsHovered);
        Assert.Equal(card.IsPointerOver, card.IsHovered);
        Assert.Equal(card.IsPointerOver, ((IModulator)place.Content!).IsHovered);

        // The hover of the used card works as before.
        window.Hover(new Point(2, 2));
        Assert.Empty(HoveredOf(shown));
        window.Hover((Control)card.HeaderToggle!);
        Assert.Equal([(IControl)place.Content!], HoveredOf(shown));
    }

    private static List<IControl> HoveredOf(LongListOfOneType shown) => shown.Items.Where(item => ((IModulator)item).IsHovered).ToList();

    [AvaloniaFact]
    public void RightClick_AUsedCard_OpensTheMenuOfItsNewItem()
    {
        var shown = ShowALongListOf(typeof(LFOModulator));
        var card = PlaceFor(shown.Screen, shown.Items[0]).Card!;
        shown.Screen.Window.RightClick((Control)card.HeaderToggle!);
        Assert.Equal(card.Title, PopupTitle.GetText(card.ContextMenu!));
        card.ContextMenu!.Close();
        shown.Screen.Window.FocusManager!.ClearFocus();

        var item = (IControl)GoToTheNextItemOf(shown, card).Content!;
        shown.Screen.Window.RightClick((Control)card.HeaderToggle!);
        Assert.Equal(((CMiX.Core.Prefabs.IPrefab)item).Name.Value, PopupTitle.GetText(card.ContextMenu!));
        card.ContextMenu!.Items.OfType<MenuItem>().Single(entry => Equals(entry.Header, "Remove")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        card.ContextMenu?.Close();
        TestServiceProviderFactory.Pump();

        Assert.DoesNotContain(item, shown.Manager.ManagerData.Items);
        Assert.Equal(LongList - 1, shown.Manager.ManagerData.Items.Count);
    }

    [AvaloniaTheory]
    [InlineData(LongList - 1, false)]
    [InlineData(LongList, true)]
    public void Scroll_AList_UsesItsCardsAgainOnlyWithMoreThan24Items(int count, bool usesThemAgain)
    {
        var shown = ShowALongListOf(typeof(LFOModulator));
        foreach (var item in shown.Items.Skip(count).ToList())
            shown.Manager.Edits.RemoveItem(item);
        TestServiceProviderFactory.Pump();

        var made = shown.Items.Select(item => ScrollToTheCardOf(shown.Screen, item).Card).Distinct().Count();

        if (usesThemAgain)
            Assert.InRange(made, 1, 8);
        else
            Assert.Equal(count, made);
    }

    // The cards of a closed filter wait, and its list is not in view. Each one comes back to its own modulator.
    [AvaloniaFact]
    public void Open_AFilterWithALongListAgain_ShowsTheSameCards()
    {
        var screen = ShowAScreen();
        // The header of the filter stays in view, so the filter does not leave.
        screen.Window.Height = 1000;
        var filter = AddAFilter(screen);
        for (var i = 0; i < LongList; i++)
            filter.ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        screen.Select(screen.LayerNode);
        var places = PlacesOf(screen).Where(place => place.Content is LFOModulator).ToList();
        var cards = places.Select(place => place.Card).ToList();
        Assert.Contains(cards, card => card is not null);

        for (var call = 0; call < 2; call++)
        {
            ((Wave)filter).IsExpanded = false;
            AnimationFrames.RunUntil(() => !places.Any(IsInTheWindow));
            Assert.DoesNotContain(places, IsInTheWindow);
            Assert.Equal(cards, places.Select(place => place.Card));

            ((Wave)filter).IsExpanded = true;
            AnimationFrames.RunUntil(() => places.Any(IsInTheWindow));
            TestServiceProviderFactory.Pump();
            Assert.Equal(cards[0], places[0].Card);
        }
    }

    // ---- an item or the list goes

    private sealed record Removed(WeakReference Item, WeakReference Place, WeakReference Card);

    // The card waits when its item goes. It leaves the list at once, before any other job.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Removed RemoveAnItemWhoseCardWaits(LongListOfOneType shown)
    {
        foreach (var index in new[] { 10, 20, 0 })
            ScrollToTheCardOf(shown.Screen, shown.Items[index]);
        var place = PlacesOf(shown.Screen).First(place => place.Card is not null && !IsInTheWindow(place));
        var card = place.Card!;
        var item = (IControl)place.Content!;
        var list = (ItemsControl)card.Parent!;

        var removed = new Removed(new(item), new(place), new(card));
        shown.Manager.Edits.RemoveItem(item);
        Assert.DoesNotContain(card, list.GetLogicalChildren());
        Assert.Null(card.Parent);
        Assert.Null(place.Card);
        shown.Screen.UndoManager.Clear();
        return removed;
    }

    [AvaloniaFact]
    public void Remove_AnItemWhileItsCardWaits_LetsTheCardGoAtOnceAndNothingHoldsTheItem()
    {
        var shown = ShowALongListOf(typeof(LFOModulator));

        var removed = RemoveAnItemWhoseCardWaits(shown);
        for (var i = 0; i < 4; i++)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            TestServiceProviderFactory.Pump();
            GarbageCollection.Collect();
        }

        Assert.False(removed.Item.IsAlive, "The item is still in memory.");
        Assert.False(removed.Place.IsAlive, "The place is still in memory.");
        Assert.False(removed.Card.IsAlive, "The card is still in memory.");
    }
}
