// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Entities;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Badges;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views.Tree.Badges;
using CMiX.UI.Controls.Collection;
using Xunit;
using Camera = CMiX.Core.Rendering.Cameras.Camera;
using LightEntity = CMiX.Core.Rendering.Lights.LightEntity;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree.Badges;

// The card of an item counts the same modulators as the tree row of that item.
public class CardModulatorCountTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    // The tree row and the card of one item.
    private sealed record Shown(IModulatable Item, TreeNode Row, Card Card)
    {
        public PrefabManager Modulators => Item.ModulatorManager;

        public void AssertCounts(int expected)
        {
            TestServiceProviderFactory.Pump();
            KindCount[] counts = expected == 0 ? [] : [new KindCount(TreeCategory.Modulator, expected)];
            Assert.Equal(counts, Row.Badges.KindCounts);
            Assert.Equal(counts, SectionBadges.GetState(Card)!.KindCounts);
        }
    }

    // A type that no list of the project can hold fails in ListOf.
    private static IEnumerable<Type> ItemTypes() =>
        typeof(IModulatable).Assembly.GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract)
            .Where(type => IsFilter(type) || IsSource(type) || typeof(IModulatable).IsAssignableFrom(type))
            .OrderBy(type => type.FullName, StringComparer.Ordinal);

    private static bool IsFilter(Type type) => typeof(ITextureFilter).IsAssignableFrom(type);

    private static bool IsSource(Type type) => typeof(ITextureSource).IsAssignableFrom(type);

    public static TheoryData<Type> Items() => new(ItemTypes());

    public static TheoryData<Type, int> ItemsAndCounts()
    {
        var data = new TheoryData<Type, int>();
        foreach (var type in ItemTypes())
        {
            data.Add(type, 0);
            data.Add(type, 1);
            data.Add(type, 3);
        }

        return data;
    }

    // The list of the project that holds an item of this type.
    private static PrefabManager ListOf(TreeFixtures.Scene scene, Type type)
    {
        if (IsSource(type))
            return scene.Composition.LayerManager;

        if (IsFilter(type))
            return scene.Layer.TextureModifierManager;

        if (ListRules.CanHold(scene.Layer.GetType(), type))
            return scene.Layer.ModifierManager;

        if (ListRules.CanHold(typeof(Entity), type))
            return ModifiersOfNew(scene.Layer.ModelEntityManager, typeof(Entity));

        if (ListRules.CanHold(typeof(TextEntity), type))
            return ModifiersOfNew(scene.Layer.ModelEntityManager, typeof(TextEntity));

        if (ListRules.CanHold(typeof(Camera), type))
            return ModifiersOfNew(scene.Layer.CameraManager, typeof(Camera));

        Assert.True(ListRules.CanHold(typeof(LightEntity), type), $"{type.Name}: no owner can hold this modifier.");
        return ModifiersOfNew(scene.Layer.LightManager, typeof(LightEntity));
    }

    private static PrefabManager ModifiersOfNew(PrefabManager owners, Type ownerType)
    {
        owners.AddItem(ownerType);
        return ((IModifiable)owners.ManagerData.Items[^1]).ModifierManager;
    }

    private static void AddModulators(IModulatable item, int count)
    {
        for (var i = 0; i < count; i++)
            item.ModulatorManager.AddItem(typeof(LFOModulator));
    }

    private Shown Show(Type type, int modulators)
    {
        PrefabManager list = null!;
        var scene = TreeFixtures.CreateScene([1], s =>
        {
            list = ListOf(s, type);
            list.AddItem(type);
            AddModulators((IModulatable)list.ManagerData.Items[^1], modulators);
        });
        var item = list.ManagerData.Items[^1];
        Assert.IsType(type, item);
        Close(item);

        Control view = new ListCardModifier { DataContext = list, Caption = "Add" };
        if (IsSource(type))
            view = new ListCardComposable { DataContext = list, ItemType = type };

        windows.Add(new Window { Content = new ScrollViewer { Content = view }, Width = 500, Height = 1000 }).Show();
        TestServiceProviderFactory.Pump();

        var card = view.GetVisualDescendants().OfType<Card>().Single(candidate => candidate.DataContext == item);
        // The card of a composable is always open at the start.
        Assert.Equal(IsSource(type), card.IsExpanded);
        return new Shown((IModulatable)item, scene.All().Single(entry => entry.Item == item), card);
    }

    // The card is closed when the view shows it.
    private static void Close(object item)
    {
        if (item is Core.Texturing.TextureShaderBase filter)
            filter.IsExpanded = false;
        else if (item is Modifier modifier)
            modifier.IsExpanded = false;
    }

    [AvaloniaTheory]
    [MemberData(nameof(ItemsAndCounts))]
    public void Count_EveryItemWithModulators_EqualsItsTreeRow(Type type, int modulators) =>
        Show(type, modulators).AssertCounts(modulators);

    [AvaloniaTheory]
    [MemberData(nameof(Items))]
    public void Count_AModulatorAddedThenRemoved_FollowsTheListAsItsTreeRow(Type type)
    {
        var shown = Show(type, 1);

        AddModulators(shown.Item, 1);
        shown.AssertCounts(2);

        shown.Modulators.RemoveItem(shown.Modulators.ManagerData.Items[0]);
        shown.AssertCounts(1);

        shown.Modulators.RemoveItem(shown.Modulators.ManagerData.Items[0]);
        shown.AssertCounts(0);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Items))]
    public void Count_AModulatorAssignedToEveryValue_StaysOne(Type type)
    {
        var shown = Show(type, 1);
        var modulator = (IModulator)shown.Modulators.ManagerData.Items[0];
        var values = shown.Item.Modulators.Bindables.ToList();

        foreach (var value in values)
            value.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs.First(value.CanBind)));
        Assert.All(values, value => Assert.True(value.IsModulated));
        shown.AssertCounts(1);

        foreach (var value in values)
            value.SetModulatorCommand.Execute(null);
        Assert.All(values, value => Assert.False(value.IsModulated));
        shown.AssertCounts(1);
    }
}
