using CMiX.Core;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Core.Undo;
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

namespace CMiX.Studio.Avalonia.Tests.Tree.Nodes
{
    // The tree shows what an item holds: its textures, its filters and its modifiers, as groups under it.
    public class ProjectTreeGroupsTests
    {
        // A composition with two layers.
        private static Scene CreateScene() => TreeFixtures.CreateScene([2]);

        [Fact]
        public void Build_ACompositionNode_HasTheLayersThenTheFilterAndModifierGroups()
        {
            var scene = CreateScene();

            Assert.Equal(new[] { "Layers", "Filters", "Modifiers" }, Scene.Headers(scene.CompositionNode));
            Assert.All(scene.CompositionNode.Children, child => Assert.Null(child.Item));
            Assert.Same(scene.Composition.LayerManager, Scene.Group<LayersGroup>(scene.CompositionNode).ChildManager);
            Assert.Equal(new[] { true, true }, Scene.LayersOf(scene.CompositionNode).Children.Select(child => child.Item is not null));
            Assert.Same(scene.Composition.TextureModifierManager, Scene.Group<FiltersGroup>(scene.CompositionNode).ChildManager);
            Assert.Same(scene.Composition.ModifierManager, Scene.Group<ModifiersGroup>(scene.CompositionNode).ChildManager);
        }

        [Fact]
        public void Build_ALayerNode_HasEntitiesFiltersModifiersThenCamerasAndLights()
        {
            var scene = CreateScene();

            Assert.Equal(new[] { "Entities", "Filters", "Modifiers", "Cameras", "Lights" }, Scene.Headers(scene.LayerNode));
            Assert.Same(scene.Layer.TextureModifierManager, Scene.Group<FiltersGroup>(scene.LayerNode).ChildManager);
            Assert.Same(scene.Layer.ModifierManager, Scene.Group<ModifiersGroup>(scene.LayerNode).ChildManager);
        }

        [Theory]
        [InlineData(typeof(Entity), new[] { "Textures", "Modifiers" })]
        [InlineData(typeof(FullscreenQuad), new[] { "Textures" })]
        [InlineData(typeof(TextEntity), new[] { "Modifiers" })]
        public void Build_AnEntityNode_HasTheGroupsOfWhatItHolds(Type type, string[] expected)
        {
            var scene = CreateScene();
            scene.Layer.ModelEntityManager.AddItem(type);

            var entity = Scene.Group<EntitiesGroup>(scene.LayerNode).Children[0];

            Assert.Equal(expected, Scene.Headers(entity));
        }

        [Fact]
        public void Build_ACameraOrALightNode_HasItsModifiers()
        {
            var scene = CreateScene();
            scene.Layer.CameraManager.AddItem(typeof(Camera));
            scene.Layer.LightManager.AddItem(typeof(LightEntity));

            Assert.Equal(new[] { "Modifiers" }, Scene.Headers(Scene.Group<CamerasGroup>(scene.LayerNode).Children[0]));
            Assert.Equal(new[] { "Modifiers" }, Scene.Headers(Scene.Group<LightsGroup>(scene.LayerNode).Children[0]));
        }

        [Fact]
        public void Add_AModifierToAnEntity_ShowsItInTheModifiersGroup()
        {
            var scene = CreateScene();
            scene.Layer.ModelEntityManager.AddItem(typeof(Entity));
            var entity = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];

            entity.ModifierManager.AddItem(typeof(TranslateModifier));

            var node = Assert.Single(Scene.Group<ModifiersGroup>(Scene.Group<EntitiesGroup>(scene.LayerNode).Children[0]).Children);
            Assert.Same(entity.ModifierManager.ManagerData.Items[0], node.Item);
            Assert.Same(entity.ModifierManager, node.Owner);
            Assert.Equal(((IPrefab)node.Item!).Name.Value, node.Header);
            Assert.Equal("Modifier", node.IconKey);
        }

        [Fact]
        public void Add_AFilterToALayer_ShowsItInTheFiltersGroup()
        {
            var scene = CreateScene();

            scene.Layer.TextureModifierManager.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));

            var node = Assert.Single(Scene.Group<FiltersGroup>(scene.LayerNode).Children);
            Assert.IsType<CMiX.Core.Texturing.Filters.Blur>(node.Item);
            Assert.Equal("Filter", node.IconKey);
        }

        [Fact]
        public void Add_ATextureToAnEntity_ShowsItInTheTexturesGroupWithItsFilters()
        {
            var scene = CreateScene();
            scene.Layer.ModelEntityManager.AddItem(typeof(Entity));
            var entity = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];

            entity.Texture.DiffuseTexture.TextureManager.AddItem(typeof(CMiX.Core.Texturing.Sources.Image));

            var entityNode = Scene.Group<EntitiesGroup>(scene.LayerNode).Children[0];
            var texture = Assert.Single(Scene.Group<TexturesGroup>(entityNode).Children);
            Assert.IsType<CMiX.Core.Texturing.Sources.Image>(texture.Item);
            Assert.Equal("Texture", texture.IconKey);
            Assert.Equal(new[] { "Filters" }, Scene.Headers(texture));
        }

        [Fact]
        public void Change_TheLayersOfAComposition_KeepsTheGroupsAfterTheLayers()
        {
            var scene = CreateScene();

            var layers = Scene.LayersOf(scene.CompositionNode);

            scene.Composition.LayerManager.AddItem(typeof(Layer));
            Assert.Equal(3, layers.Children.Count);

            scene.Composition.LayerManager.MoveItem(0, 2);
            Assert.Equal(scene.Composition.LayerManager.ManagerData.Items, layers.Children.Select(child => child.Item));

            scene.Composition.LayerManager.RemoveItem(scene.Composition.LayerManager.ManagerData.Items[0]);
            Assert.Equal(2, layers.Children.Count);

            // The groups of the composition stay after its Layers entry.
            Assert.Equal(new[] { "Layers", "Filters", "Modifiers" }, Scene.Headers(scene.CompositionNode));
        }

        [Fact]
        public void Reset_TheListOfAComposition_KeepsItsGroups()
        {
            var scene = CreateScene();

            scene.Composition.LayerManager.ClearItems();

            Assert.Equal(new[] { "Layers", "Filters", "Modifiers" }, Scene.Headers(scene.CompositionNode));
            Assert.Empty(Scene.LayersOf(scene.CompositionNode).Children);
        }

        [Fact]
        public void Build_AGroupNode_KnowsItsOwnerAndItsList()
        {
            var scene = CreateScene();
            scene.Layer.ModelEntityManager.AddItem(typeof(Entity));
            var entity = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];
            var entityNode = Scene.Group<EntitiesGroup>(scene.LayerNode).Children[0];

            var modifiers = Assert.IsType<ModifiersGroup>(Scene.Group<ModifiersGroup>(entityNode).Group);
            Assert.Same(entity, modifiers.Owner);
            Assert.Same(entity.ModifierManager, modifiers.Manager);
            Assert.Equal(typeof(Entity), modifiers.OwnerType);

            var textures = Assert.IsType<TexturesGroup>(Scene.Group<TexturesGroup>(entityNode).Group);
            Assert.Same(entity.Texture.DiffuseTexture.TextureManager, textures.Manager);

            var filters = Assert.IsType<FiltersGroup>(Scene.Group<FiltersGroup>(scene.LayerNode).Group);
            Assert.Equal(typeof(Layer), filters.OwnerType);
            Assert.IsType<EntitiesGroup>(Scene.Group<EntitiesGroup>(scene.LayerNode).Group);
        }

        [Fact]
        public void Select_AModifierNode_SelectsTheChainDownToTheModifier()
        {
            var scene = CreateScene();
            scene.Layer.ModelEntityManager.AddItem(typeof(Entity));
            var entity = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];
            entity.ModifierManager.AddItem(typeof(TranslateModifier));
            entity.ModifierManager.AddItem(typeof(ScaleModifier));
            var node = Scene.Group<ModifiersGroup>(Scene.Group<EntitiesGroup>(scene.LayerNode).Children[0]).Children[0];

            scene.Tree.SelectedNode = node;

            Assert.Same(scene.Composition, scene.Project.CompositionManager.SelectedItem);
            Assert.Same(scene.Layer, scene.Composition.LayerManager.SelectedItem);
            Assert.Same(entity, scene.Layer.ModelEntityManager.SelectedItem);
            Assert.Same(node.Item, entity.ModifierManager.SelectedItem);
        }

        // The enabled entries of the Add panel of a node, without the composition that every node enables.
        private static List<TreeAdd> OwnAddsOf(ProjectTree tree, TreeNode node) =>
            tree.GetAddGroups(node).SelectMany(group => group.Leaves).Where(add => add.Enabled && add.Id != TreeAddIds.Composition).ToList();

        private static IEnumerable<string> Sorted(IEnumerable<string> labels) => labels.OrderBy(label => label, StringComparer.Ordinal);

        [Fact]
        public void GetAddGroups_TheGroupOfModifiers_OffersAndAddsTheModifiersOfItsOwner()
        {
            var scene = CreateScene();
            scene.Layer.ModelEntityManager.AddItem(typeof(Entity));
            var entity = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];
            var group = Scene.Group<ModifiersGroup>(Scene.Group<EntitiesGroup>(scene.LayerNode).Children[0]);

            var adds = OwnAddsOf(scene.Tree, group);

            Assert.Equal(Sorted(AddableTypes.ForOwner(typeof(Entity)).Select(AddableTypes.LabelOf)), Sorted(adds.Select(add => add.Header)));
            Assert.Contains(adds, add => add.Header == AddableTypes.LabelOf(typeof(TranslateModifier)));
            adds.Single(add => add.Header == AddableTypes.LabelOf(typeof(TranslateModifier))).Execute!();
            Assert.IsType<TranslateModifier>(Assert.Single(entity.ModifierManager.ManagerData.Items));
            Assert.Single(group.Children);
        }

        [Fact]
        public void GetAddGroups_TheGroupOfModifiersOfALayer_EnablesTheModifiersOfALayer()
        {
            var scene = CreateScene();
            var group = Scene.Group<ModifiersGroup>(scene.LayerNode);

            var headers = OwnAddsOf(scene.Tree, group).Select(add => add.Header).ToList();

            Assert.Equal(Sorted(AddableTypes.ForOwner(typeof(Layer)).Select(AddableTypes.LabelOf)), Sorted(headers));
            Assert.Equal(new[] { "Alpha", "Visibility" }, Sorted(headers));
        }

        [Fact]
        public void GetAddGroups_TheGroupOfFilters_OffersAndAddsTheFilters()
        {
            var scene = CreateScene();
            var group = Scene.Group<FiltersGroup>(scene.LayerNode);

            var adds = OwnAddsOf(scene.Tree, group);

            Assert.Equal(Sorted(AddableTypes.ForInterface(typeof(ITextureFilter)).Select(AddableTypes.LabelOf)), Sorted(adds.Select(add => add.Header)));
            adds.Single(add => add.Header == AddableTypes.LabelOf(typeof(Blur))).Execute!();
            Assert.IsType<Blur>(Assert.Single(scene.Layer.TextureModifierManager.ManagerData.Items));
        }

        [Fact]
        public void GetAddGroups_TheGroupOfTextures_OffersAndAddsTheTextureSources()
        {
            var scene = CreateScene();
            scene.Layer.ModelEntityManager.AddItem(typeof(Entity));
            var entity = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];
            var group = Scene.Group<TexturesGroup>(Scene.Group<EntitiesGroup>(scene.LayerNode).Children[0]);

            var adds = OwnAddsOf(scene.Tree, group);

            Assert.Contains(adds, add => add.Header == AddableTypes.LabelOf(typeof(CMiX.Core.Texturing.Sources.Image)));
            adds.Single(add => add.Header == AddableTypes.LabelOf(typeof(CMiX.Core.Texturing.Sources.Image))).Execute!();
            Assert.IsType<CMiX.Core.Texturing.Sources.Image>(Assert.Single(entity.Texture.DiffuseTexture.TextureManager.ManagerData.Items));
        }

        [Fact]
        public void Build_AModifierFilterOrTexture_HasNoModulatorChild()
        {
            var scene = CreateScene();
            scene.Layer.TextureModifierManager.AddItem(typeof(Blur));
            scene.Layer.ModelEntityManager.AddItem(typeof(Entity));
            var entity = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];
            entity.ModifierManager.AddItem(typeof(TranslateModifier));
            entity.Texture.DiffuseTexture.TextureManager.AddItem(typeof(CMiX.Core.Texturing.Sources.Image));
            var entityNode = Scene.Group<EntitiesGroup>(scene.LayerNode).Children[0];
            var nodes = new[]
            {
                Scene.Group<FiltersGroup>(scene.LayerNode).Children[0],
                Scene.Group<ModifiersGroup>(entityNode).Children[0],
                Scene.Group<TexturesGroup>(entityNode).Children[0]
            };

            foreach (var node in nodes)
            {
                ((CMiX.Core.Modulation.IModulatable)node.Item!).ModulatorManager.AddItem(typeof(LFOModulator));

                Assert.DoesNotContain(node.Children, child => child.Category == TreeCategory.Modulator || child.Item is IModulator);
                Assert.DoesNotContain(scene.Tree.GetAddGroups(node), group => group.Category == TreeCategory.Modulator);
            }
        }

        [Fact]
        public void Execute_TheModifierEntryOfAnEntity_AddsTheModifierToTheEntity()
        {
            var scene = CreateScene();
            scene.Layer.ModelEntityManager.AddItem(typeof(Entity));
            var entityNode = Scene.Group<EntitiesGroup>(scene.LayerNode).Children[0];

            var modifier = scene.Tree.GetAddGroups(entityNode).Single(group => group.Header == "Modifier").Items
                .Single(add => add.Enabled && add.Header == AddableTypes.LabelOf(typeof(ScaleModifier)));
            modifier.Execute!();
            Assert.IsType<ScaleModifier>(Assert.Single(((Entity)entityNode.Item!).ModifierManager.ManagerData.Items));
        }
        [Fact]
        public void Drop_AModifierOfAnEntity_ReordersOrMovesItToAnotherEntity()
        {
            var scene = CreateScene();
            scene.Layer.ModelEntityManager.AddItem(typeof(Entity));
            scene.Layer.ModelEntityManager.AddItem(typeof(Entity));
            var first = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];
            var second = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[1];
            first.ModifierManager.AddItem(typeof(TranslateModifier));
            first.ModifierManager.AddItem(typeof(ScaleModifier));
            second.ModifierManager.AddItem(typeof(TranslateModifier));
            var entities = Scene.Group<EntitiesGroup>(scene.LayerNode);
            var modifiers = Scene.Group<ModifiersGroup>(entities.Children[0]);
            var foreignGroup = Scene.Group<ModifiersGroup>(entities.Children[1]);
            var service = new TreeDropRules();

            Assert.True(service.CanDrop(modifiers.Children[1], modifiers.Children[0], DropPosition.Before));
            var moved = modifiers.Children[1].Item;
            service.Drop(modifiers.Children[1], modifiers.Children[0], DropPosition.Before);
            Assert.Same(moved, first.ModifierManager.ManagerData.Items[0]);

            // To an entry of the other entity, and inside its group.
            Assert.True(service.CanDrop(modifiers.Children[0], foreignGroup.Children[0], DropPosition.After));
            Assert.True(service.CanDrop(modifiers.Children[0], foreignGroup, DropPosition.Inside));
            Assert.True(service.Drop(modifiers.Children[0], foreignGroup, DropPosition.Inside).Moved);
            Assert.Single(first.ModifierManager.ManagerData.Items);
            Assert.Same(moved, second.ModifierManager.ManagerData.Items[^1]);
        }

        [Fact]
        public void CanDrop_AnItem_IsTrueOnlyForAListOfItsKind()
        {
            var scene = CreateScene();
            scene.Layer.ModelEntityManager.AddItem(typeof(Entity));
            scene.Layer.TextureModifierManager.AddItem(typeof(Blur));
            var entity = (Entity)scene.Layer.ModelEntityManager.ManagerData.Items[0];
            entity.ModifierManager.AddItem(typeof(TranslateModifier));
            var entityNode = Scene.Group<EntitiesGroup>(scene.LayerNode).Children[0];
            var modifier = Scene.Group<ModifiersGroup>(entityNode).Children[0];
            var filter = Scene.Group<FiltersGroup>(scene.LayerNode).Children[0];
            var service = new TreeDropRules();

            // A modifier does not go to filters, and a filter does not go to modifiers.
            Assert.False(service.CanDrop(modifier, Scene.Group<FiltersGroup>(scene.LayerNode), DropPosition.Inside));
            Assert.False(service.CanDrop(modifier, filter, DropPosition.After));
            Assert.False(service.CanDrop(filter, Scene.Group<ModifiersGroup>(entityNode), DropPosition.Inside));
            Assert.False(service.CanDrop(filter, modifier, DropPosition.After));
        }

        [Fact]
        public void Drop_AFilter_MovesToAnotherLayerOrAComposition()
        {
            var scene = CreateScene();
            var other = (Layer)scene.Composition.LayerManager.ManagerData.Items[1];
            scene.Layer.TextureModifierManager.AddItem(typeof(Blur));
            var filter = (Blur)scene.Layer.TextureModifierManager.ManagerData.Items[0];
            var service = new TreeDropRules();
            var otherFilters = Scene.Group<FiltersGroup>(scene.CompositionNode.Children[0].Children[1]);

            Assert.True(service.CanDrop(Scene.Group<FiltersGroup>(scene.LayerNode).Children[0], otherFilters, DropPosition.Inside));
            Assert.True(service.Drop(Scene.Group<FiltersGroup>(scene.LayerNode).Children[0], otherFilters, DropPosition.Inside).Moved);
            Assert.Empty(scene.Layer.TextureModifierManager.ManagerData.Items);
            Assert.Same(filter, Assert.Single(other.TextureModifierManager.ManagerData.Items));

            var compositionFilters = Scene.Group<FiltersGroup>(scene.CompositionNode);
            Assert.True(service.Drop(otherFilters.Children[0], compositionFilters, DropPosition.Inside).Moved);
            Assert.Same(filter, Assert.Single(scene.Composition.TextureModifierManager.ManagerData.Items));
        }

        [Fact]
        public void CanDrag_AnEntryOrAGroup_IsTrueForTheEntryOnly()
        {
            var scene = CreateScene();
            scene.Layer.TextureModifierManager.AddItem(typeof(Blur));
            var filters = Scene.Group<FiltersGroup>(scene.LayerNode);

            Assert.True(scene.Tree.CanDrag(filters.Children[0]));
            Assert.False(scene.Tree.CanDrag(filters));
        }


        [Fact]
        public void GetAddGroups_TheLayersEntry_OffersALayerAndAddsItToItsComposition()
        {
            var scene = CreateScene();
            var layers = Scene.LayersOf(scene.CompositionNode);

            var add = Assert.Single(OwnAddsOf(scene.Tree, layers));
            add.Execute!.Invoke();

            Assert.Equal("entry.add-layer", add.Id);
            Assert.Equal(3, scene.Composition.LayerManager.ManagerData.Items.Count);
        }

        [Fact]
        public void GetAddGroups_TheCompositionsEntry_EnablesOnlyAComposition()
        {
            var scene = CreateScene();

            var add = Assert.Single(scene.Tree.GetAddGroups(scene.Tree.CompositionsNode()).SelectMany(group => group.Items), item => item.Enabled);
            add.Execute!.Invoke();

            Assert.Equal("entry.add-composition", add.Id);
            Assert.Equal(2, scene.Project.CompositionManager.ManagerData.Items.Count);
        }

        [Fact]
        public void GetAddGroups_TheLayersEntry_EnablesTheCompositionAndTheLayer()
        {
            var scene = CreateScene();

            var enabled = scene.Tree.GetAddGroups(Scene.LayersOf(scene.CompositionNode))
                .SelectMany(group => group.Items).Where(item => item.Enabled).Select(item => item.Id).ToList();

            Assert.Equal(new[] { "entry.add-composition", "entry.add-layer" }, enabled);
        }

        [Fact]
        public void Hide_TheCompositionsEntry_GreysTheCompositionsAndTheirLayers()
        {
            var scene = CreateScene();
            var layer = scene.LayerNode;

            scene.Project.CompositionManager.Hidden.Value = true;

            Assert.True(scene.Tree.CompositionsNode().IsHidden);
            Assert.False(scene.Tree.CompositionsNode().IsUnderHiddenParent);
            Assert.True(scene.CompositionNode.IsUnderHiddenParent);
            Assert.True(layer.IsUnderHiddenParent);
        }

        [Fact]
        public void Hide_TheLayersEntry_GreysTheLayersAndNotTheFiltersOfTheComposition()
        {
            var scene = CreateScene();

            Scene.LayersOf(scene.CompositionNode).Group!.Manager.Hidden.Value = true;

            Assert.True(scene.LayerNode.IsUnderHiddenParent);
            Assert.False(Scene.Group<FiltersGroup>(scene.CompositionNode).IsUnderHiddenParent);
            Assert.False(scene.CompositionNode.IsUnderHiddenParent);
        }
    }
}
