// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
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
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Number;
using Xunit;
using Camera = CMiX.Core.Rendering.Cameras.Camera;
using Entity = CMiX.Core.Entities.Entity;
using LFOModulator = CMiX.Core.Modulation.Modulators.LFOModulator;
using LightEntity = CMiX.Core.Rendering.Lights.LightEntity;
using TextEntity = CMiX.Core.Entities.TextEntity;
using Wave = CMiX.Core.Texturing.Filters.Wave;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Areas;

// The body of a card leaves the window when it is not in view, and comes back as the same control with the values of now.
public class KeptBodyTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static List<ContentControlInTurn> BodiesOf(PanelInspectorScreen screen) =>
        screen.Editor.GetVisualDescendants().OfType<Card>().Select(card => card.Content).OfType<ContentControlInTurn>().ToList();

    private static Control? InTheWindow(ContentControlInTurn control) => control.GetVisualChildren().OfType<Control>().SingleOrDefault();

    private static Control Made(ContentControlInTurn control) => control.GetLogicalChildren().OfType<Control>().Single();

    private static void ScrollTo(PanelInspectorScreen screen, double place)
    {
        var end = screen.Scroller.Extent.Height - screen.Scroller.Viewport.Height;
        screen.Scroller.Offset = new Vector(0, Math.Clamp(place, 0, end));
        TestServiceProviderFactory.Pump();
    }

    private static double PlaceOf(PanelInspectorScreen screen, Visual part) =>
        part.TranslatePoint(default, (Visual)screen.Scroller.Content!)!.Value.Y;

    // The values and the texts that the controls of a view show, from the top.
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

    // A new view of the item at the same place.
    private static List<string> ShownByANewView(ContentControlInTurn control)
    {
        var item = control.Content;
        control.SetCurrentValue(ContentControl.ContentProperty, null);
        control.SetCurrentValue(ContentControl.ContentProperty, item);
        TestServiceProviderFactory.Pump();
        return ShownBy(InTheWindow(control)!);
    }

    // Changes the values while the body is out, and gives true when the body shows a new value after its return.
    private static bool ShowsANewValueAfterTheReturn(PanelInspectorScreen screen, ContentControlInTurn control, ValueKind kind)
    {
        ScrollTo(screen, PlaceOf(screen, control));
        var body = InTheWindow(control);
        Assert.NotNull(body);
        var before = ShownBy(body);

        var isLow = PlaceOf(screen, control) > screen.Scroller.Extent.Height / 2;
        ScrollTo(screen, isLow ? 0 : double.MaxValue);
        Assert.True(InTheWindow(control) is null, $"The body of {control.Content} does not leave the window.");
        ChangeValuesOf(control.Content!, kind);

        ScrollTo(screen, PlaceOf(screen, control));
        Assert.Same(body, InTheWindow(control));
        var after = ShownBy(body);
        Assert.Equal(ShownByANewView(control), after);
        Assert.NotSame(body, InTheWindow(control));
        return !before.SequenceEqual(after);
    }

    // Gives the names of the types whose body shows a new value after its return. A body that shows no number and no switch shows a choice or a text.
    private static List<string> CheckEveryCard(PanelInspectorScreen screen, TreeNode node, IReadOnlyCollection<Type> types)
    {
        screen.Window.Height = 500;
        screen.Select(node);
        return BodiesOf(screen).DistinctBy(control => control.Content!.GetType())
            .Where(control => types.Contains(control.Content!.GetType())).ToList()
            .Where(control => Enum.GetValues<ValueKind>().Any(kind => ShowsANewValueAfterTheReturn(screen, control, kind)))
            .Select(control => control.Content!.GetType().Name).ToList();
    }

    private static void AssertChecked(int count, IReadOnlyCollection<Type> types, List<string> found)
    {
        var missing = types.Select(type => type.Name).Except(found).ToList();
        Assert.True(missing.Count == 0, "These bodies do not show a new value: " + string.Join(", ", missing));
        Assert.Equal(count, found.Count);
    }

    [AvaloniaFact]
    public void Return_OfTheBodyOfEveryModulator_ShowsTheSameControlWithTheNewValues()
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
    public void Return_OfTheBodyOfEveryFilter_ShowsTheSameControlWithTheNewValues(int half, int count)
    {
        var types = AddableTypes.ForInterface(typeof(ITextureFilter)).Where((_, index) => index % 2 == half).ToList();
        var screen = PanelInspectorScreen.Show(windows);
        foreach (var type in types)
            screen.Layer.TextureModifierManager.Edits.AddItem(type);

        AssertChecked(count, types, CheckEveryCard(screen, screen.LayerNode, types));
    }

    [AvaloniaFact]
    public void Return_OfTheBodyOfEveryModifier_ShowsTheSameControlWithTheNewValues()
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

            // Enough cards, so each body has a place far from the view.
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

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<WeakReference> InspectAFilter(PanelInspectorScreen screen)
    {
        screen.Layer.TextureModifierManager.Edits.AddItem(typeof(Wave));
        var filter = screen.Layer.TextureModifierManager.ManagerData.Items[^1];
        for (var i = 0; i < 12; i++)
            ((IModulatable)filter).ModulatorManager.Edits.AddItem(typeof(LFOModulator));
        TestServiceProviderFactory.Pump();
        screen.Select(screen.Rows<FiltersGroup>()[^1]);

        var bodies = BodiesOf(screen);
        Assert.Equal(12, bodies.Count);
        Assert.True(bodies.Count(body => InTheWindow(body) is null) > 6);
        ScrollTo(screen, 1500);
        var references = bodies.Select(body => new WeakReference(Made(body))).Append(new WeakReference(filter)).ToList();

        screen.Select(screen.Rows<CamerasGroup>()[0]);
        screen.Layer.TextureModifierManager.Edits.RemoveItem(filter);
        screen.UndoManager.Clear();
        TestServiceProviderFactory.Pump();
        return references;
    }

    [AvaloniaFact]
    public void Inspect_AnotherItem_LetsTheFilterAndTheBodiesThatNeverCameIntoViewLeaveTheMemory()
    {
        var screen = PanelInspectorScreen.Show(windows);
        screen.Window.Height = 500;

        var references = InspectAFilter(screen);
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
}
