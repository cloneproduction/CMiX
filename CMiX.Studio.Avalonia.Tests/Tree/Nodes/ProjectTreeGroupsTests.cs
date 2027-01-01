using Avalonia.Headless.XUnit;
using CMiX.Core;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;
using Project = CMiX.Core.Compositing.Project;

namespace CMiX.Studio.Avalonia.Tests.Tree.Nodes;

// The tree shows what an item holds: its textures, its filters and its modifiers, as rows under it.
public class ProjectTreeGroupsTests
{
    // A composition with two layers.
    private static Scene CreateScene() => TreeFixtures.CreateScene([2]);

    [Fact]
    public void Build_ACompositionNode_ShowsItsLayersThenItsModifiers()
    {
        var scene = CreateScene();

        Assert.Equal(new[] { "Layers", "Modifiers" }, Scene.ListKinds(scene.CompositionNode));
        Assert.All(scene.CompositionNode.Children, child => Assert.NotNull(child.Item));
        Assert.Same(scene.Composition.LayerManager, scene.CompositionNode.Lists[0].Manager);
        Assert.Equal(scene.Composition.LayerManager.ManagerData.Items, Scene.LayersOf(scene.CompositionNode).Select(child => child.Item));
        Assert.Same(scene.Composition.ModifierManager, scene.CompositionNode.Lists[1].Manager);
    }

    [Fact]
    public void Build_ALayerNode_ShowsFiltersEntitiesCamerasLightsThenModifiers()
    {
        var scene = CreateScene();

        Assert.Equal(new[] { "Filters", "Entities", "Cameras", "Lights", "Modifiers" }, Scene.ListKinds(scene.LayerNode));
        Assert.Same(scene.Layer.TextureModifierManager, scene.LayerNode.Lists[0].Manager);
        Assert.Same(scene.Layer.ModifierManager, scene.LayerNode.Lists[4].Manager);
    }

    [Theory]
    [InlineData(typeof(Entity), new[] { "Textures", "TextureInputs", "TextureInputs", "TextureInputs", "Modifiers" })]
    [InlineData(typeof(FullscreenQuad), new[] { "Textures", "TextureInputs" })]
    [InlineData(typeof(TextEntity), new[] { "Modifiers" })]
    public void Build_AnEntityNode_HasTheListsOfWhatItHolds(Type type, string[] expected)
    {
        var scene = CreateScene();
        scene.Layer.ModelEntityManager.Edits.AddItem(type);

        var entity = Scene.Rows<EntitiesGroup>(scene.LayerNode)[0];

        Assert.Equal(expected, Scene.ListKinds(entity));
    }

    [Fact]
    public void Build_ACameraOrALightNode_HasItsModifiers()
    {
        var scene = CreateScene();
        scene.Layer.CameraManager.Edits.AddItem(typeof(Camera));
        scene.Layer.LightManager.Edits.AddItem(typeof(LightEntity));

        Assert.Equal(new[] { "Modifiers" }, Scene.ListKinds(Scene.Rows<CamerasGroup>(scene.LayerNode)[0]));
        Assert.Equal(new[] { "Modifiers" }, Scene.ListKinds(Scene.Rows<LightsGroup>(scene.LayerNode)[0]));
    }

    [Fact]
    public void Add_AModifierToAnEntity_ShowsItUnderTheEntity()
    {
        var scene = CreateScene();
        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];

        entity.ModifierManager.Edits.AddItem(typeof(TranslateModifier));

        var node = Assert.Single(Scene.Rows<ModifiersGroup>(Scene.Rows<EntitiesGroup>(scene.LayerNode)[0]));
        Assert.Same(entity.ModifierManager.ManagerData.Items[0], node.Item);
        Assert.Same(entity.ModifierManager, node.Owner);
        Assert.Equal(((IPrefab)node.Item!).Name.Value, node.Header);
        Assert.Equal("Modifier", node.IconKey);
    }

    [Fact]
    public void Add_AFilterToALayer_ShowsItUnderTheLayer()
    {
        var scene = CreateScene();

        scene.Layer.TextureModifierManager.Edits.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));

        var node = Assert.Single(Scene.Rows<FiltersGroup>(scene.LayerNode));
        Assert.IsType<CMiX.Core.Texturing.Filters.Blur>(node.Item);
        Assert.Equal("Filter", node.IconKey);
    }

    [Fact]
    public void Add_ATextureToAnEntity_ShowsItUnderTheEntityWithItsFilters()
    {
        var scene = CreateScene();
        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];

        entity.Texture.DiffuseTexture.TextureManager.Edits.AddItem(typeof(CMiX.Core.Texturing.Sources.Image));

        var entityNode = Scene.Rows<EntitiesGroup>(scene.LayerNode)[0];
        var texture = Assert.Single(Scene.Rows<TexturesGroup>(entityNode));
        Assert.IsType<CMiX.Core.Texturing.Sources.Image>(texture.Item);
        Assert.Equal("Texture", texture.IconKey);
        Assert.Equal(new[] { "Filters" }, Scene.ListKinds(texture));
    }

    [Fact]
    public void Change_TheLayersOfAComposition_KeepsTheModifiersAfterTheLayers()
    {
        var scene = CreateScene();
        scene.Composition.ModifierManager.Edits.AddItem(typeof(AlphaModifier));
        var modifier = scene.Composition.ModifierManager.ManagerData.Items[0];

        scene.Composition.LayerManager.Edits.AddItem(typeof(Layer));
        Assert.Equal(3, Scene.LayersOf(scene.CompositionNode).Length);

        scene.Composition.LayerManager.Edits.MoveItem(0, 2);
        Assert.Equal(scene.Composition.LayerManager.ManagerData.Items, Scene.LayersOf(scene.CompositionNode).Select(child => child.Item));

        scene.Composition.LayerManager.Edits.RemoveItem(scene.Composition.LayerManager.ManagerData.Items[0]);
        Assert.Equal(2, Scene.LayersOf(scene.CompositionNode).Length);

        Assert.Same(modifier, scene.CompositionNode.Children[^1].Item);
    }

    [Fact]
    public void Reset_TheLayersOfAComposition_KeepsItsLists()
    {
        var scene = CreateScene();

        scene.Composition.LayerManager.ClearItems();

        Assert.Equal(new[] { "Layers", "Modifiers" }, Scene.ListKinds(scene.CompositionNode));
        Assert.Empty(Scene.LayersOf(scene.CompositionNode));
    }

    [Fact]
    public void Build_AnItemNode_KnowsTheOwnerOfEachOfItsLists()
    {
        var scene = CreateScene();
        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];
        var entityNode = Scene.Rows<EntitiesGroup>(scene.LayerNode)[0];

        var modifiers = Assert.Single(entityNode.Lists, list => list.Group is ModifiersGroup).Group;
        Assert.Same(entity, modifiers.Owner);
        Assert.Same(entity.ModifierManager, modifiers.Manager);

        var textures = Assert.Single(entityNode.Lists, list => list.Group is TexturesGroup).Group;
        Assert.Same(entity.Texture.DiffuseTexture.TextureManager, textures.Manager);

        var filters = Assert.Single(scene.LayerNode.Lists, list => list.Group is FiltersGroup).Group;
        Assert.Same(scene.Layer, filters.Owner);
        Assert.Single(scene.LayerNode.Lists, list => list.Group is EntitiesGroup);
    }

    [Fact]
    public void Select_AModifierNode_SelectsTheChainDownToTheModifier()
    {
        var scene = CreateScene();
        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];
        entity.ModifierManager.Edits.AddItem(typeof(TranslateModifier));
        entity.ModifierManager.Edits.AddItem(typeof(ScaleModifier));
        var node = Scene.Rows<ModifiersGroup>(Scene.Rows<EntitiesGroup>(scene.LayerNode)[0])[0];

        scene.Tree.Selection.SelectedNode = node;

        Assert.Same(scene.Composition, scene.Project.CompositionManager.SelectedItem);
        Assert.Same(scene.Layer, scene.Composition.LayerManager.SelectedItem);
        Assert.Same(entity, scene.Layer.ModelEntityManager.SelectedItem);
        Assert.Same(node.Item, entity.ModifierManager.SelectedItem);
    }

    // The enabled entries of the Add panel of a node, without the composition that every node enables.
    private static List<TreeAdd> OwnAddsOf(ProjectTree tree, TreeNode node) =>
        tree.Adds.GetAddGroups(node).SelectMany(group => group.Leaves).Where(add => add.Enabled && add.Id != TreeAddIds.Composition).ToList();

    private static IEnumerable<string> Sorted(IEnumerable<string> labels) => labels.OrderBy(label => label, StringComparer.Ordinal);

    [AvaloniaFact]
    public void GetAddGroups_AnEntity_OffersAndAddsTheTextureSources()
    {
        var scene = CreateScene();
        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];

        var adds = OwnAddsOf(scene.Tree, Scene.Rows<EntitiesGroup>(scene.LayerNode)[0]);

        Assert.Contains(adds, add => add.Header == AddableTypes.LabelOf(typeof(CMiX.Core.Texturing.Sources.Image)));
        adds.Single(add => add.Header == AddableTypes.LabelOf(typeof(CMiX.Core.Texturing.Sources.Image))).Execute!();
        Assert.IsType<CMiX.Core.Texturing.Sources.Image>(Assert.Single(entity.Texture.DiffuseTexture.TextureManager.ManagerData.Items));
    }

    [AvaloniaFact]
    public void Build_AModifierFilterOrTexture_HasNoModulatorChild()
    {
        var scene = CreateScene();
        scene.Layer.TextureModifierManager.Edits.AddItem(typeof(Blur));
        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];
        entity.ModifierManager.Edits.AddItem(typeof(TranslateModifier));
        entity.Texture.DiffuseTexture.TextureManager.Edits.AddItem(typeof(CMiX.Core.Texturing.Sources.Image));
        var entityNode = Scene.Rows<EntitiesGroup>(scene.LayerNode)[0];
        var nodes = new[]
        {
            Scene.Rows<FiltersGroup>(scene.LayerNode)[0],
            Scene.Rows<ModifiersGroup>(entityNode)[0],
            Scene.Rows<TexturesGroup>(entityNode)[0]
        };

        foreach (var node in nodes)
        {
            ((CMiX.Core.Modulation.IModulatable)node.Item!).ModulatorManager.Edits.AddItem(typeof(LFOModulator));

            Assert.DoesNotContain(node.Children, child => child.Category == TreeCategory.Modulator || child.Item is IModulator);
            Assert.DoesNotContain(scene.Tree.Adds.GetAddGroups(node), group => group.Category == TreeCategory.Modulator);
        }
    }

    [AvaloniaFact]
    public void Execute_TheModifierEntryOfAnEntity_AddsTheModifierToTheEntity()
    {
        var scene = CreateScene();
        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entityNode = Scene.Rows<EntitiesGroup>(scene.LayerNode)[0];

        var modifier = scene.Tree.Adds.GetAddGroups(entityNode).Single(group => group.Header == "Modifier").Items
            .Single(add => add.Enabled && add.Header == AddableTypes.LabelOf(typeof(ScaleModifier)));
        modifier.Execute!();
        Assert.IsType<ScaleModifier>(Assert.Single(((Entity)entityNode.Item!).ModifierManager.ManagerData.Items));
    }
    [Fact]
    public void Drop_AModifierOfAnEntity_ReordersOrCopiesItToAnotherEntity()
    {
        var scene = CreateScene();
        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var first = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];
        var second = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[1];
        first.ModifierManager.Edits.AddItem(typeof(TranslateModifier));
        first.ModifierManager.Edits.AddItem(typeof(ScaleModifier));
        second.ModifierManager.Edits.AddItem(typeof(TranslateModifier));
        var entities = Scene.Rows<EntitiesGroup>(scene.LayerNode);
        var modifiers = Scene.Rows<ModifiersGroup>(entities[0]);
        var foreign = Scene.Rows<ModifiersGroup>(entities[1]);
        var service = new TreeDropRules();

        Assert.True(service.CanDrop(modifiers[1], modifiers[0], DropPosition.Before));
        var moved = modifiers[1].Item;
        scene.Drop(modifiers[1], modifiers[0], DropPosition.Before);
        Assert.Same(moved, first.ModifierManager.ManagerData.Items[0]);

        // To an entry of the other entity, and inside the other entity.
        modifiers = Scene.Rows<ModifiersGroup>(entities[0]);
        Assert.True(service.CanDrop(modifiers[0], foreign[0], DropPosition.After));
        Assert.True(service.CanDrop(modifiers[0], entities[1], DropPosition.Inside));
        Assert.True(scene.Drop(modifiers[0], entities[1], DropPosition.Inside).Moved);
        Assert.Equal(2, first.ModifierManager.ManagerData.Items.Count);
        Assert.NotSame(moved, second.ModifierManager.ManagerData.Items[^1]);
        Assert.IsType(moved!.GetType(), second.ModifierManager.ManagerData.Items[^1]);
    }

    [Fact]
    public void CanDrop_AnItem_IsTrueOnlyForAListOfItsKind()
    {
        var scene = CreateScene();
        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        scene.Layer.TextureModifierManager.Edits.AddItem(typeof(Blur));
        var entity = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];
        entity.ModifierManager.Edits.AddItem(typeof(TranslateModifier));
        var entityNode = Scene.Rows<EntitiesGroup>(scene.LayerNode)[0];
        var modifier = Scene.Rows<ModifiersGroup>(entityNode)[0];
        var filter = Scene.Rows<FiltersGroup>(scene.LayerNode)[0];
        var service = new TreeDropRules();

        // A modifier does not go to filters, and a filter does not go to modifiers.
        Assert.False(service.CanDrop(modifier, filter, DropPosition.Inside));
        Assert.False(service.CanDrop(modifier, filter, DropPosition.After));
        Assert.False(service.CanDrop(filter, entityNode, DropPosition.Inside));
        Assert.False(service.CanDrop(filter, modifier, DropPosition.After));
    }

    [Fact]
    public void Drop_AFilter_MovesToAnotherLayer()
    {
        var scene = CreateScene();
        var other = (Layer)scene.Composition.LayerManager.ManagerData.Items[1];
        scene.Layer.TextureModifierManager.Edits.AddItem(typeof(Blur));
        var filter = (Blur)scene.Layer.TextureModifierManager.ManagerData.Items[0];
        var service = new TreeDropRules();
        var otherFilters = scene.LayerNodeOfA(1);

        Assert.True(service.CanDrop(Scene.Rows<FiltersGroup>(scene.LayerNode)[0], otherFilters, DropPosition.Inside));
        Assert.True(scene.Drop(Scene.Rows<FiltersGroup>(scene.LayerNode)[0], otherFilters, DropPosition.Inside).Moved);
        Assert.Empty(scene.Layer.TextureModifierManager.ManagerData.Items);
        Assert.Same(filter, Assert.Single(other.TextureModifierManager.ManagerData.Items));
    }

    [Fact]
    public void CanDrag_AFilterEntry_IsTrue()
    {
        var scene = CreateScene();
        scene.Layer.TextureModifierManager.Edits.AddItem(typeof(Blur));

        Assert.True(scene.Tree.Drag.CanDrag(Scene.Rows<FiltersGroup>(scene.LayerNode)[0]));
    }

    [AvaloniaFact]
    public void GetAddGroups_ACompositionEntry_OffersALayerAndAddsItToTheComposition()
    {
        var scene = CreateScene();

        var add = Assert.Single(OwnAddsOf(scene.Tree, scene.CompositionNode), add => add.Category == TreeCategory.Layer);
        add.Execute!.Invoke();

        Assert.Equal("entry.add-layer", add.Id);
        Assert.Equal(3, scene.Composition.LayerManager.ManagerData.Items.Count);
    }
}
