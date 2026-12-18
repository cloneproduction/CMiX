using CMiX.Core.Entities;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Camera = CMiX.Core.Rendering.Cameras.Camera;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;
using CMiX.Core;
using CMiX.Core.Prefabs;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;
using Entity = CMiX.Core.Entities.Entity;
using LightEntity = CMiX.Core.Rendering.Lights.LightEntity;
using Project = CMiX.Core.Compositing.Project;

namespace CMiX.Studio.Avalonia.Tests.Tree.Add
{
    // ProjectTree.GetAddGroups gives the Add panel what it shows. Every node gets the same groups in the same order. An entry that the node
    // cannot take is there, not enabled. What a node can take comes from the interfaces of the node.
    public class ProjectTreeAddGroupsTests
    {
        private static readonly string[] AllGroups = { "Composable", "Content", "Texture", "Filter", "Modifier" };

        // A composition with two layers.
        private static Scene CreateScene() => TreeFixtures.CreateScene([2]);

        private static string[] Headers(IEnumerable<TreeAddGroup> groups) => groups.Select(group => group.Header).ToArray();

        private static TreeAddGroup GroupOf(IEnumerable<TreeAddGroup> groups, string header) => groups.Single(group => group.Header == header);

        // The headers of the entries of a group that the node can take, at every depth.
        private static string[] Enabled(IEnumerable<TreeAddGroup> groups, string header) =>
            GroupOf(groups, header).Leaves.Where(item => item.Enabled).Select(item => item.Header).ToArray();

        private static int EnabledCount(IEnumerable<TreeAddGroup> groups, string header) => Enabled(groups, header).Length;

        // The entities of a layer: an entity, a fullscreen quad, a text, a camera and a light.
        private static Scene SceneWithContent()
        {
            var scene = CreateScene();
            scene.Layer.ModelEntityManager.AddItem(typeof(Entity));
            scene.Layer.ModelEntityManager.AddItem(typeof(FullscreenQuad));
            scene.Layer.ModelEntityManager.AddItem(typeof(TextEntity));
            scene.Layer.CameraManager.AddItem(typeof(Camera));
            scene.Layer.LightManager.AddItem(typeof(LightEntity));
            scene.Layer.TextureModifierManager.AddItem(typeof(Blur));
            return scene;
        }

        [Fact]
        public void GetAddGroups_AnyNode_ListsTheSameGroupsInTheSameOrder()
        {
            var scene = SceneWithContent();

            foreach (var node in scene.All().Cast<TreeNode?>().Append(null))
                Assert.Equal(AllGroups, Headers(scene.Tree.GetAddGroups(node)));
        }

        [Fact]
        public void GetAddGroups_AnyNode_ListsTheSameEntries()
        {
            var scene = SceneWithContent();
            var expected = scene.Tree.GetAddGroups(null).SelectMany(group => group.Leaves).Select(item => item.Id).ToList();

            foreach (var node in scene.All())
                Assert.Equal(expected, scene.Tree.GetAddGroups(node).SelectMany(group => group.Leaves).Select(item => item.Id));
        }

        [Fact]
        public void GetAddGroups_TheFilterGroup_HoldsOneEntryPerCategoryThatOpensItsFilters()
        {
            var scene = CreateScene();
            var filters = AddableTypes.ForInterface(typeof(ITextureFilter));

            var filter = GroupOf(scene.Tree.GetAddGroups(scene.LayerNode), "Filter");

            Assert.Equal(Enum.GetNames<FilterCategory>(), filter.Items.Select(item => item.Header));
            Assert.All(filter.Items, item => Assert.Null(item.Execute));
            Assert.All(filter.Items, item => Assert.True(item.Enabled));
            Assert.All(filter.Items, item => Assert.Equal(TreeCategory.Filter, item.Group!.Category));
            Assert.Equal(filters.Select(AddableTypes.LabelOf).OrderBy(label => label, StringComparer.Ordinal), filter.Leaves.Select(leaf => leaf.Header).OrderBy(label => label, StringComparer.Ordinal));
            Assert.Equal(
                filters.Where(type => FilterCategoryAttribute.Of(type) == FilterCategory.Blur).Select(AddableTypes.LabelOf),
                filter.Items.Single(item => item.Header == "Blur").Group!.Items.Select(item => item.Header));
        }

        [Fact]
        public void GetAddGroups_TheTextureGroup_HoldsOneEntryPerCategoryThatOpensItsSources()
        {
            var scene = CreateScene();
            var sources = AddableTypes.ForInterface(typeof(ITextureSource));

            var texture = GroupOf(scene.Tree.GetAddGroups(scene.LayerNode), "Texture");

            Assert.Equal(Enum.GetNames<SourceCategory>(), texture.Items.Select(item => item.Header));
            Assert.All(texture.Items, item => Assert.Null(item.Execute));
            Assert.All(texture.Items, item => Assert.Equal(TreeCategory.Texture, item.Group!.Category));
            Assert.Equal(sources.Select(AddableTypes.LabelOf).OrderBy(label => label, StringComparer.Ordinal), texture.Leaves.Select(leaf => leaf.Header).OrderBy(label => label, StringComparer.Ordinal));
            Assert.Equal(
                new[] { "Bubble Noise", "Fbm", "Lava", "Liquish", "Noise", "Voronoi", "Voronoise", "White Noise" },
                texture.Items.Single(item => item.Header == "Noise").Group!.Items.Select(item => item.Header));
        }

        [Fact]
        public void GetAddGroups_ANodeThatTakesNoFilter_DisablesEveryCategoryEntry()
        {
            var scene = CreateScene();

            var filter = GroupOf(scene.Tree.GetAddGroups(null), "Filter");

            Assert.All(filter.Items, item => Assert.False(item.Enabled));
            Assert.All(filter.Leaves, item => Assert.False(item.Enabled));
        }

        [Fact]
        public void GetAddGroups_NoNode_EnablesOnlyTheProject()
        {
            var scene = CreateScene();

            var groups = scene.Tree.GetAddGroups(null);

            Assert.Equal(new[] { "Composition" }, groups.SelectMany(group => group.Items).Where(item => item.Enabled).Select(item => item.Header));
        }

        [Fact]
        public void GetAddGroups_ACompositionNode_EnablesTheLayerTheFiltersAndTheModifiersOfItsType()
        {
            var scene = CreateScene();

            var groups = scene.Tree.GetAddGroups(scene.CompositionNode);

            Assert.Equal(new[] { "Composition", "Layer" }, Enabled(groups, "Composable"));
            Assert.Empty(Enabled(groups, "Content"));
            Assert.Empty(Enabled(groups, "Texture"));
            Assert.Equal(AddableTypes.ForInterface(typeof(ITextureFilter)).Count, EnabledCount(groups, "Filter"));
            Assert.Equal(AddableTypes.ForOwner(typeof(Composition)).Count, EnabledCount(groups, "Modifier"));
        }

        [Fact]
        public void GetAddGroups_ALayerNode_EnablesTheContentTheFiltersAndTheModifiersOfItsType()
        {
            var scene = CreateScene();

            var groups = scene.Tree.GetAddGroups(scene.LayerNode);

            Assert.Equal(new[] { "Composition" }, Enabled(groups, "Composable"));
            Assert.Equal(new[] { "Entity", "Fullscreen Quad", "Text", "Camera", "Light" }, Enabled(groups, "Content"));
            Assert.Empty(Enabled(groups, "Texture"));
            Assert.Equal(AddableTypes.ForInterface(typeof(ITextureFilter)).Count, EnabledCount(groups, "Filter"));
            Assert.Equal(AddableTypes.ForOwner(typeof(Layer)).Count, EnabledCount(groups, "Modifier"));
        }

        [Theory]
        [InlineData(typeof(Entity), true, true)]
        [InlineData(typeof(FullscreenQuad), true, false)]
        [InlineData(typeof(TextEntity), false, true)]
        public void GetAddGroups_AnEntityNode_EnablesWhatTheEntityHolds(Type type, bool textures, bool modifiers)
        {
            var scene = CreateScene();
            scene.Layer.ModelEntityManager.AddItem(type);
            var entity = Scene.Group<EntitiesGroup>(scene.LayerNode).Children[0];

            var groups = scene.Tree.GetAddGroups(entity);

            Assert.Equal(textures, EnabledCount(groups, "Texture") > 0);
            Assert.Equal(modifiers, EnabledCount(groups, "Modifier") > 0);
            Assert.Empty(Enabled(groups, "Content"));
            Assert.Empty(Enabled(groups, "Filter"));
        }

        [Fact]
        public void GetAddGroups_ACameraOrALightNode_EnablesOnlyModifiers()
        {
            var scene = CreateScene();
            scene.Layer.CameraManager.AddItem(typeof(Camera));
            scene.Layer.LightManager.AddItem(typeof(LightEntity));

            foreach (var node in new[] { Scene.Group<CamerasGroup>(scene.LayerNode).Children[0], Scene.Group<LightsGroup>(scene.LayerNode).Children[0] })
            {
                var groups = scene.Tree.GetAddGroups(node);

                Assert.True(EnabledCount(groups, "Modifier") > 0);
                Assert.Empty(Enabled(groups, "Texture"));
                Assert.Empty(Enabled(groups, "Filter"));
                Assert.Empty(Enabled(groups, "Content"));
            }
        }

        [Fact]
        public void GetAddGroups_AFilterNode_HasNoModulatorGroup()
        {
            var scene = SceneWithContent();
            var filter = Scene.Group<FiltersGroup>(scene.LayerNode).Children[0];

            var groups = scene.Tree.GetAddGroups(filter);

            Assert.DoesNotContain(groups, group => group.Category == TreeCategory.Modulator || group.Header == "Modulator");
        }

        [Fact]
        public void GetAddGroups_AGroupEntry_EnablesOnlyTheKindOfItsOwnList()
        {
            var scene = CreateScene();

            Assert.Equal(new[] { "Camera" }, Enabled(scene.Tree.GetAddGroups(Scene.Group<CamerasGroup>(scene.LayerNode)), "Content"));
            Assert.Equal(new[] { "Light" }, Enabled(scene.Tree.GetAddGroups(Scene.Group<LightsGroup>(scene.LayerNode)), "Content"));
            Assert.Equal(new[] { "Entity", "Fullscreen Quad", "Text" }, Enabled(scene.Tree.GetAddGroups(Scene.Group<EntitiesGroup>(scene.LayerNode)), "Content"));

            var filters = scene.Tree.GetAddGroups(Scene.Group<FiltersGroup>(scene.LayerNode));
            Assert.Equal(AddableTypes.ForInterface(typeof(ITextureFilter)).Count, EnabledCount(filters, "Filter"));
            Assert.Empty(Enabled(filters, "Content"));
        }

        [Fact]
        public void GetAddGroups_TheModifiersGroupOfAnEntity_EnablesTheModifiersOfThatEntity()
        {
            var scene = CreateScene();
            scene.Layer.ModelEntityManager.AddItem(typeof(Entity));
            var group = Scene.Group<ModifiersGroup>(Scene.Group<EntitiesGroup>(scene.LayerNode).Children[0]);

            var groups = scene.Tree.GetAddGroups(group);

            Assert.Equal(AddableTypes.ForOwner(typeof(Entity)).Count, EnabledCount(groups, "Modifier"));
            Assert.Empty(Enabled(groups, "Texture"));
        }

        [Fact]
        public void GetAddGroups_EveryNode_EnablesTheCompositionAndEveryEnabledEntryHasAnAction()
        {
            var scene = SceneWithContent();

            foreach (var node in scene.All())
            {
                var groups = scene.Tree.GetAddGroups(node);

                Assert.Contains("Composition", Enabled(groups, "Composable"));
                foreach (var item in groups.SelectMany(group => group.Leaves))
                    Assert.Equal(item.Enabled, item.Execute is not null);
            }
        }

        [Fact]
        public void GetAddGroups_TheEntries_HaveNoWordAddAndTheirKind()
        {
            var scene = CreateScene();

            var groups = scene.Tree.GetAddGroups(scene.LayerNode);

            Assert.DoesNotContain(groups.SelectMany(group => group.Leaves), item => item.Header.StartsWith("Add ", StringComparison.Ordinal));
            Assert.Equal(
                new TreeCategory?[] { TreeCategory.Entity, TreeCategory.Entity, TreeCategory.Entity, TreeCategory.Camera, TreeCategory.Light },
                GroupOf(groups, "Content").Items.Select(item => item.Category));
            Assert.Equal(TreeCategory.Entity, GroupOf(groups, "Content").Category);
            Assert.All(GroupOf(groups, "Filter").Items, item => Assert.Equal(TreeCategory.Filter, item.Category));
            Assert.All(GroupOf(groups, "Filter").Leaves, item => Assert.Equal(TreeCategory.Filter, item.Category));
            Assert.All(GroupOf(groups, "Modifier").Items, item => Assert.Equal(TreeCategory.Modifier, item.Category));
            Assert.All(GroupOf(groups, "Texture").Items, item => Assert.Equal(TreeCategory.Texture, item.Category));
        }

        [Fact]
        public void Execute_TheEntriesOfALayerNode_AddWhatTheyName()
        {
            var scene = CreateScene();
            var content = GroupOf(scene.Tree.GetAddGroups(scene.LayerNode), "Content");

            content.Items.Single(item => item.Header == "Camera").Execute!();
            content.Items.Single(item => item.Header == "Entity").Execute!();

            Assert.Single(scene.Layer.CameraManager.ManagerData.Items);
            Assert.Single(scene.Layer.ModelEntityManager.ManagerData.Items);
        }

        [Fact]
        public void Execute_TheEntriesOfTheComposableGroup_AddALayerAndAComposition()
        {
            var scene = CreateScene();
            var layers = scene.A.LayerManager.ManagerData.Items.Count;
            var compositions = scene.Project.CompositionManager.ManagerData.Items.Count;
            var groups = scene.Tree.GetAddGroups(scene.CompositionNode);

            GroupOf(groups, "Composable").Items[0].Execute!();
            GroupOf(groups, "Composable").Items[1].Execute!();

            Assert.Equal(layers + 1, scene.A.LayerManager.ManagerData.Items.Count);
            Assert.Equal(compositions + 1, scene.Project.CompositionManager.ManagerData.Items.Count);
        }

        // The state of the five commands: add, duplicate, move up, move down, remove.
        private static bool[] CommandsEnabled(ProjectTree tree) => new[]
        {
            tree.AddItemCommand.CanExecute(null),
            tree.DuplicateItemCommand.CanExecute(null),
            tree.MoveItemUpCommand.CanExecute(null),
            tree.MoveItemDownCommand.CanExecute(null),
            tree.RemoveItemCommand.CanExecute(null)
        };

        [Fact]
        public void CanExecute_NothingSelected_EnablesOnlyAddForAComposition()
        {
            var scene = TreeFixtures.CreateScene();
            scene.Tree.SelectedNode = null;

            Assert.Equal(new[] { true, false, false, false, false }, CommandsEnabled(scene.Tree));

            scene.Tree.AddItemCommand.Execute(EntryOf(scene.Tree, null, TreeAddIds.Composition));

            Assert.Equal(3, scene.Project.CompositionManager.ManagerData.Items.Count);
            Assert.IsType<Composition>(scene.Project.CompositionManager.ManagerData.Items[2]);
        }

        [Fact]
        public void AddAtTargetCommand_PointerOverTheTree_AsksTheViewForTheMenu()
        {
            var scene = TreeFixtures.CreateScene();
            var asked = 0;
            scene.Tree.AttachView(new TreeViewHooks { IsPointerOverTree = () => true, AddAtTarget = () => asked++ });

            Assert.True(scene.Tree.AddAtTargetCommand.CanExecute(null));
            scene.Tree.AddAtTargetCommand.Execute(null);

            Assert.Equal(1, asked);
            Assert.Equal(2, scene.Project.CompositionManager.ManagerData.Items.Count);
        }

        [Fact]
        public void AddAtTargetCommand_NothingSelected_AddsNothingAtOnce()
        {
            var scene = TreeFixtures.CreateScene();
            scene.Tree.SelectedNode = null;
            scene.Tree.AttachView(new TreeViewHooks { IsPointerOverTree = () => true });

            scene.Tree.AddAtTargetCommand.Execute(null);

            Assert.Equal(2, scene.Project.CompositionManager.ManagerData.Items.Count);
        }

        [Fact]
        public void AddAtTargetCommand_PointerAwayFromTheTree_CannotRun()
        {
            var scene = TreeFixtures.CreateScene();

            Assert.False(scene.Tree.AddAtTargetCommand.CanExecute(null));
        }

        [Fact]
        public void Add_WithACompositionSelected_AddsALayerToIt()
        {
            var scene = TreeFixtures.CreateScene();
            scene.Tree.SelectedNode = scene.Tree.CompositionNodes()[1];

            EntryOf(scene.Tree, scene.Tree.SelectedNode, TreeAddIds.Layer).Execute!.Invoke();

            Assert.Equal(2, scene.B.LayerManager.ManagerData.Items.Count);
            Assert.Equal(2, scene.A.LayerManager.ManagerData.Items.Count);
        }

        [Fact]
        public void CanExecute_TheFirstAndTheLastComposition_StopsMovesPastTheEdge()
        {
            var scene = TreeFixtures.CreateScene();

            scene.Tree.SelectedNode = scene.Tree.CompositionNodes()[0];
            Assert.Equal(new[] { true, true, false, true, true }, CommandsEnabled(scene.Tree));

            scene.Tree.SelectedNode = scene.Tree.CompositionNodes()[1];
            Assert.Equal(new[] { true, true, true, false, true }, CommandsEnabled(scene.Tree));
        }

        // The entry of the Add panel of a node, by id.
        private static TreeAdd EntryOf(ProjectTree tree, TreeNode? node, string id) =>
            tree.GetAddGroups(node).SelectMany(group => group.Leaves).Single(item => item.Id == id);

        [Fact]
        public void Add_WithTheCamerasOrLightsGroupSelected_AddsACameraOrALight()
        {
            var scene = TreeFixtures.CreateScene();
            var layer = scene.LayerOfA(0);

            EntryOf(scene.Tree, scene.Group<CamerasGroup>(0), AddableTypes.ContentEntryOf(typeof(Camera)).Id).Execute!.Invoke();
            EntryOf(scene.Tree, scene.Group<LightsGroup>(0), AddableTypes.ContentEntryOf(typeof(LightEntity)).Id).Execute!.Invoke();

            Assert.IsType<Camera>(Assert.Single(layer.CameraManager.ManagerData.Items));
            Assert.IsType<LightEntity>(Assert.Single(layer.LightManager.ManagerData.Items));
        }

        [Theory]
        [InlineData(typeof(EntitiesGroup))]
        [InlineData(typeof(CamerasGroup))]
        [InlineData(typeof(LightsGroup))]
        public void CanExecute_AGroupSelected_EnablesOnlyAdd(System.Type group)
        {
            var scene = TreeFixtures.CreateScene();
            scene.Tree.SelectedNode = scene.Group(0, group);

            Assert.Equal(new[] { true, false, false, false, false }, CommandsEnabled(scene.Tree));
        }

        [Fact]
        public void CanExecute_AnEntitySelected_EnablesEveryCommand()
        {
            var scene = TreeFixtures.CreateScene();
            scene.LayerOfA(0).ModelEntityManager.AddItem(typeof(Entity));
            scene.LayerOfA(0).ModelEntityManager.AddItem(typeof(Entity));
            var group = scene.Group<EntitiesGroup>(0);

            // Add is on: a composition can be added whatever is selected.
            scene.Tree.SelectedNode = group.Children[0];
            Assert.Equal(new[] { true, true, false, true, true }, CommandsEnabled(scene.Tree));

            scene.Tree.SelectedNode = group.Children[1];
            Assert.Equal(new[] { true, true, true, false, true }, CommandsEnabled(scene.Tree));
        }

        [Fact]
        public void Duplicate_ALayer_PutsTheCopyRightAfterIt()
        {
            var scene = TreeFixtures.CreateScene();
            var original = scene.LayerOfA(0);
            scene.Tree.SelectedNode = scene.LayerNodeOfA(0);

            scene.Tree.DuplicateItemCommand.Execute(null);

            Assert.Equal(3, scene.A.LayerManager.ManagerData.Items.Count);
            Assert.Same(original, scene.A.LayerManager.ManagerData.Items[0]);
            Assert.NotSame(original, scene.A.LayerManager.ManagerData.Items[1]);
        }

        [Fact]
        public void MoveDownAndMoveUp_AComposition_MoveIt()
        {
            var scene = TreeFixtures.CreateScene();
            scene.Tree.SelectedNode = scene.Tree.CompositionNodes()[0];

            scene.Tree.MoveItemDownCommand.Execute(null);
            Assert.Equal(new IControl[] { scene.B, scene.A }, scene.Project.CompositionManager.ManagerData.Items);
            Assert.Same(scene.A, scene.Tree.SelectedNode!.Item);

            scene.Tree.MoveItemUpCommand.Execute(null);
            Assert.Equal(new IControl[] { scene.A, scene.B }, scene.Project.CompositionManager.ManagerData.Items);
        }

        [Fact]
        public void Remove_ALayer_TakesItOutOfItsComposition()
        {
            var scene = TreeFixtures.CreateScene();
            var second = scene.LayerOfA(1);
            scene.Tree.SelectedNode = scene.LayerNodeOfA(0);

            scene.Tree.RemoveItemCommand.Execute(null);

            Assert.Equal(new IControl[] { second }, scene.A.LayerManager.ManagerData.Items);
        }

        [Fact]
        public void Select_AnotherNode_RaisesCanExecuteChanged()
        {
            var scene = TreeFixtures.CreateScene();
            var raised = 0;
            scene.Tree.MoveItemDownCommand.CanExecuteChanged += (_, _) => raised++;

            scene.Tree.SelectedNode = scene.Tree.CompositionNodes()[0];

            Assert.True(raised > 0);
        }

        [Fact]
        public void CanExecute_AChangeOfTheLists_FollowsTheTree()
        {
            var scene = TreeFixtures.CreateScene();
            scene.Tree.SelectedNode = scene.LayerNodeOfA(0);
            Assert.True(scene.Tree.MoveItemDownCommand.CanExecute(null));
            var raised = 0;
            scene.Tree.MoveItemDownCommand.CanExecuteChanged += (_, _) => raised++;

            // The second layer leaves: the selected layer is now the last one.
            scene.A.LayerManager.RemoveItem(scene.LayerOfA(1));

            Assert.False(scene.Tree.MoveItemDownCommand.CanExecute(null));
            Assert.True(raised > 0);
        }

        [Fact]
        public void CanExecute_TheCursorOnAnotherEntry_FollowsTheCursorEntry()
        {
            var scene = TreeFixtures.CreateScene();
            scene.Tree.SelectedNode = scene.LayerNodeOfA(0);
            var raised = 0;
            scene.Tree.MoveItemUpCommand.CanExecuteChanged += (_, _) => raised++;

            scene.Tree.CursorNode = scene.LayerNodeOfA(1);

            Assert.True(raised > 0);
            Assert.Same(scene.LayerNodeOfA(1), scene.Tree.TargetNode);
            Assert.Equal(new[] { true, true, true, false, true }, CommandsEnabled(scene.Tree));
        }

        [Fact]
        public void TargetNode_TheCursorOnAGroup_FollowsTheCursorEntry()
        {
            var scene = TreeFixtures.CreateScene();
            scene.Tree.SelectedNode = scene.LayerNodeOfA(0);

            scene.Tree.CursorNode = scene.Group<CamerasGroup>(0);

            Assert.Same(scene.Group<CamerasGroup>(0), scene.Tree.TargetNode);
            Assert.Equal(new[] { true, false, false, false, false }, CommandsEnabled(scene.Tree));
        }

        [Fact]
        public void TargetNode_SelectionChanges_FollowsTheSelectedNode()
        {
            var provider = TestServiceProviderFactory.Create();
            var project = provider.GetRequiredService<Project>();
            project.CompositionManager.AddItem(typeof(Composition));
            var tree = TreeFixtures.CreateTree(provider);

            tree.SelectedNode = tree.CompositionNodes()[0];

            Assert.Same(tree.CompositionNodes()[0], tree.TargetNode);
            Assert.True(tree.AddItemCommand.CanExecute(null));
        }
    }
}
