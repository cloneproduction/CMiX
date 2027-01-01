// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Add;

// The entries of the Add panel put the new item at its place in the project.
public class TreeAddCatalogueTests
{
    private readonly Scene scene = TreeFixtures.CreateScene([1, 1]);

    private PrefabManager Stack => scene.A.LayerManager;

    private static IReadOnlyList<IControl> ItemsOf(PrefabManager list) => list.ManagerData.Items;

    private static IControl Added(PrefabManager list, Type type)
    {
        list.Edits.AddItem(type);
        return list.ManagerData.Items[^1];
    }

    private void Select(IControl item) =>
        scene.Tree.Selection.SelectedNode = scene.All().Single(row => ReferenceEquals(row.Item, item));

    private TreeAdd EntryOf(Type type)
    {
        var id = TreeKinds.Of(type)?.AddId ?? TreeAddIds.ForType(type);
        return scene.Tree.Adds.GetAddGroups(scene.Tree.Selection.TargetNode).SelectMany(group => group.Leaves).Single(entry => entry.Id == id);
    }

    // Adds from the selected row, and gives the row that is selected after the add.
    private IControl AddFromTheSelectedRow(Type type)
    {
        EntryOf(type).Execute!();
        return scene.Tree.Selection.SelectedNode!.Item!;
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Execute_ASceneFromASceneOrItsMosaic_GoesAboveThatScene(bool fromTheMosaic)
    {
        var old = scene.Layer;
        var mosaic = Added(old.TextureModifierManager, typeof(Mosaic));
        Select(fromTheMosaic ? mosaic : old);
        scene.ClearUndo();

        for (var i = 0; i < 2; i++)
        {
            var added = AddFromTheSelectedRow(typeof(Layer));

            Assert.IsType<Layer>(added);
            Assert.Equal([added, old], ItemsOf(Stack));
            Assert.Equal(1, scene.Undo.StepCount);

            scene.Undo.Undo();
            Assert.Equal([old], ItemsOf(Stack));
            Select(fromTheMosaic ? mosaic : old);
            scene.ClearUndo();
        }
    }

    [AvaloniaFact]
    public void Execute_AnEntityFromAFilterOfTheScene_GoesIntoThatSceneInOneUndoStep()
    {
        Select(Added(scene.Layer.TextureModifierManager, typeof(Mosaic)));
        scene.ClearUndo();

        var added = AddFromTheSelectedRow(typeof(Entity));

        Assert.IsType<Entity>(added);
        Assert.Same(added, Assert.Single(ItemsOf(scene.Layer.ModelEntityManager)));
        Assert.Equal(1, scene.Undo.StepCount);

        scene.Undo.Undo();
        Assert.Empty(ItemsOf(scene.Layer.ModelEntityManager));
        Assert.Single(ItemsOf(scene.Layer.TextureModifierManager));
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Execute_AFilterNextToTheSelectedFilter_UndoSelectsThatFilterAgain(bool inTheStack)
    {
        var list = inTheStack ? Stack : scene.Layer.TextureModifierManager;
        var blur = Added(list, typeof(Blur));
        Select(blur);
        scene.ClearUndo();

        var added = AddFromTheSelectedRow(typeof(Mosaic));
        Assert.IsType<Mosaic>(added);
        Assert.Equal(1, scene.Undo.StepCount);

        scene.Undo.Undo();
        Assert.DoesNotContain(added, ItemsOf(list));
        Assert.Same(blur, scene.Tree.Selection.SelectedNode!.Item);
    }

    // The bottom filter of a stack runs first. The top own filter of a scene runs first.
    [AvaloniaFact]
    public void Add_ThreeFiltersInARow_RunInTheOrderOfTheAdds()
    {
        Type[] adds = [typeof(Blur), typeof(Mosaic), typeof(Displace)];
        var image = Added(Stack, typeof(Image));

        Select(image);
        var inTheStack = adds.Select(AddFromTheSelectedRow).ToList();
        Assert.Equal(adds, inTheStack.Select(item => item.GetType()));
        Assert.Equal([scene.Layer, .. inTheStack.AsEnumerable().Reverse(), image], ItemsOf(Stack));

        Select(scene.Layer);
        var ownFilters = adds.Select(AddFromTheSelectedRow).ToList();
        Assert.Equal(ownFilters, ItemsOf(scene.Layer.TextureModifierManager));
    }

    [AvaloniaFact]
    public void AddAt_TheOtherPlace_AddsThere()
    {
        var catalogue = new TreeAddCatalogue(scene.Provider.GetRequiredService<ControlRepository>(), scene.Provider.GetRequiredService<StackRules>());
        var image = (TextureSourceBase)Added(Stack, typeof(Image));
        var old = scene.Layer;

        Select(image);
        catalogue.AddAt(EntryOf(typeof(Blur)).Places.Other!, typeof(Blur));
        Assert.IsType<Blur>(Assert.Single(ItemsOf(image.TextureModifierManager)));

        Select(old);
        catalogue.AddAt(EntryOf(typeof(Entity)).Places.Other!, typeof(Entity));
        var made = Assert.IsType<Layer>(ItemsOf(Stack)[0]);
        Assert.IsType<Entity>(Assert.Single(ItemsOf(made.ModelEntityManager)));
        Assert.Empty(ItemsOf(old.ModelEntityManager));

        Select(scene.A);
        catalogue.AddAt(EntryOf(typeof(Image)).Places.Other!, typeof(Image));
        Assert.Equal(1, Assert.IsType<Image>(ItemsOf(scene.Project.CompositionManager)[0]).SelectedOutput.Value);
    }

    // The headers of the categories of the group, or its own header when it has no category.
    private static string[] HeadersOf(TreeAddGroup group) =>
        group.Items.Select(item => item.Group?.EnglishHeader ?? group.EnglishHeader).Distinct().ToArray();

    [AvaloniaFact]
    public void GroupOf_TheKindsWithCategories_HoldsTheTypesInTheirCategories()
    {
        var modulators = TreeAddCatalogue.GroupOf([typeof(LFOModulator), typeof(RedisFloatModulator), typeof(RandomModulator)], _ => { });
        var textures = TreeAddCatalogue.GroupOf(AddableTypes.ForInterface(typeof(ITextureSource)), _ => { });
        var filters = TreeAddCatalogue.GroupOf(AddableTypes.ForInterface(typeof(ITextureFilter)), _ => { });

        Assert.Equal(["Internal", "External"], HeadersOf(modulators));
        Assert.Equal(["LFO", "Random", "Redis Float"], modulators.Leaves.Select(leaf => leaf.Header));
        Assert.Equal(Enum.GetNames<SourceCategory>(), HeadersOf(textures));
        Assert.Equal(Enum.GetNames<FilterCategory>(), HeadersOf(filters));
        Assert.All(filters.Items, item => Assert.All(item.Group!.Items, leaf => Assert.Equal(item.EnglishHeader, FilterCategoryAttribute.Of(leaf.Type!).ToString())));
    }

    [AvaloniaFact]
    public void GroupOf_TheModifiers_HoldsTheTypesWithNoCategory()
    {
        var group = TreeAddCatalogue.GroupOf([typeof(TranslateModifier), typeof(AlphaModifier)], _ => { });

        Assert.Equal(["Modifier"], HeadersOf(group));
        Assert.Equal([typeof(TranslateModifier), typeof(AlphaModifier)], group.Items.Select(item => item.Type));
    }

    [AvaloniaFact]
    public void GroupOf_AType_RunsTheAddWithTheType()
    {
        var added = new List<Type>();
        var group = TreeAddCatalogue.GroupOf([typeof(TranslateModifier), typeof(AlphaModifier)], added.Add);

        group.Items[1].Execute!();

        Assert.Equal([typeof(AlphaModifier)], added);
    }
}
