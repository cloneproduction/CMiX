using Avalonia.Headless.XUnit;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Camera = CMiX.Core.Rendering.Cameras.Camera;
using Composition = CMiX.Core.Compositing.Composition;
using Entity = CMiX.Core.Entities.Entity;
using Layer = CMiX.Core.Compositing.Layer;
using LightEntity = CMiX.Core.Rendering.Lights.LightEntity;
using Project = CMiX.Core.Compositing.Project;

namespace CMiX.Studio.Avalonia.Tests.Tree.Add;

// TreeAddEdit.GetAddGroups gives the Add panel what it shows. Every node gets the same groups in the same order. An entry that the node
// no row from the node up to the root takes is there, not enabled.
public class ProjectTreeAddGroupsTests
{
    private static readonly string[] AllGroups = ["Composable", "Content", "Texture", "Filter", "Modifier"];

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
        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(FullscreenQuad));
        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(TextEntity));
        scene.Layer.CameraManager.Edits.AddItem(typeof(Camera));
        scene.Layer.LightManager.Edits.AddItem(typeof(LightEntity));
        scene.Layer.TextureModifierManager.Edits.AddItem(typeof(Blur));
        return scene;
    }

    [AvaloniaFact]
    public void GetAddGroups_AnyNode_ListsTheSameGroupsInTheSameOrder()
    {
        var scene = SceneWithContent();

        foreach (var node in scene.All().Cast<TreeNode?>().Append(null))
            Assert.Equal(AllGroups, Headers(scene.Tree.Adds.GetAddGroups(node)));
    }

    [AvaloniaFact]
    public void GetAddGroups_AnyNode_ListsTheSameEntries()
    {
        var scene = SceneWithContent();
        var expected = AddIdsAt(scene, null);

        foreach (var node in scene.All())
            Assert.Equal(expected, AddIdsAt(scene, node));
    }

    // The items inside an existing entry are not the same at every node, so the entry stands for them.
    private static List<string> AddIdsAt(Scene scene, TreeNode? node) =>
        scene.Tree.Adds.GetAddGroups(node)
            .SelectMany(group => group.Header == "Content" ? group.Items : group.Leaves)
            .Select(item => item.Id)
            .ToList();

    // The ids are in the settings of the user (the recent adds), so a change of language keeps them.
    [AvaloniaFact]
    public void GetAddGroups_InChinese_HasTheSameIdsInTheSameOrder()
    {
        var scene = SceneWithContent();
        var english = scene.Tree.Adds.GetAddGroups(scene.LayerNode);

        LanguageScope.RunInChinese(() =>
        {
            var chinese = scene.Tree.Adds.GetAddGroups(scene.LayerNode);

            Assert.Equal(["可合成项", "内容", "纹理", "滤镜", "修改器"], Headers(chinese));
            Assert.Equal(["组", "场景"], GroupOf(chinese, "可合成项").Items.Select(item => item.Header));
            Assert.Equal(IdsOf(english), IdsOf(chinese));
        });
    }

    [AvaloniaFact]
    public void GetAddGroups_AnItemWithTheNameLight_KeepsTheNameInChinese()
    {
        var scene = SceneWithContent();
        ((IPrefab)scene.Layer.ModelEntityManager.ManagerData.Items[0]).Name.Value = "Light";

        LanguageScope.RunInChinese(() =>
        {
            var leaves = scene.Tree.Adds.GetAddGroups(scene.LayerNodeOfA(1)).SelectMany(group => group.Leaves).ToList();

            Assert.Single(leaves, item => item.Header == "Light");
            Assert.Single(leaves, item => item.Header == "灯光");
        });
    }

    private static List<string> IdsOf(IEnumerable<TreeAddGroup> groups) => groups.SelectMany(IdsOf).ToList();

    private static IEnumerable<string> IdsOf(TreeAddGroup group)
    {
        yield return group.Id;
        foreach (var item in group.Items)
        {
            yield return item.Id;
            if (item.Group is null)
                continue;

            foreach (var id in IdsOf(item.Group))
                yield return id;
        }
    }

    [AvaloniaFact]
    public void GetAddGroups_TheFilterGroup_HoldsOneEntryPerCategoryThatOpensItsFilters()
    {
        var scene = CreateScene();
        var filters = AddableTypes.ForInterface(typeof(ITextureFilter));

        var filter = GroupOf(scene.Tree.Adds.GetAddGroups(scene.LayerNode), "Filter");

        Assert.Equal(Enum.GetNames<FilterCategory>(), filter.Items.Select(item => item.Header));
        Assert.All(filter.Items, item => Assert.Null(item.Execute));
        Assert.All(filter.Items, item => Assert.True(item.Enabled));
        Assert.All(filter.Items, item => Assert.Equal(TreeCategory.Filter, item.Group!.Category));
        Assert.Equal(filters.Select(AddableTypes.LabelOf).OrderBy(label => label, StringComparer.Ordinal), filter.Leaves.Select(leaf => leaf.Header).OrderBy(label => label, StringComparer.Ordinal));
        Assert.Equal(
            filters.Where(type => FilterCategoryAttribute.Of(type) == FilterCategory.Blur).Select(AddableTypes.LabelOf),
            filter.Items.Single(item => item.Header == "Blur").Group!.Items.Select(item => item.Header));
    }

    [AvaloniaFact]
    public void GetAddGroups_TheTextureGroup_HoldsOneEntryPerCategoryThatOpensItsSources()
    {
        var scene = CreateScene();
        var sources = AddableTypes.ForInterface(typeof(ITextureSource));

        var texture = GroupOf(scene.Tree.Adds.GetAddGroups(scene.LayerNode), "Texture");

        Assert.Equal(Enum.GetNames<SourceCategory>(), texture.Items.Select(item => item.Header));
        Assert.All(texture.Items, item => Assert.Null(item.Execute));
        Assert.All(texture.Items, item => Assert.Equal(TreeCategory.Texture, item.Group!.Category));
        Assert.Equal(sources.Select(AddableTypes.LabelOf).OrderBy(label => label, StringComparer.Ordinal), texture.Leaves.Select(leaf => leaf.Header).OrderBy(label => label, StringComparer.Ordinal));
        Assert.Equal(
            ["Bubble Noise", "Fbm", "Lava", "Liquish", "Noise", "Voronoi", "Voronoise", "White Noise"],
            texture.Items.Single(item => item.Header == "Noise").Group!.Items.Select(item => item.Header));
    }

    [AvaloniaFact]
    public void GetAddGroups_ANodeThatTakesNoFilter_OffersTheFiltersToItsScene()
    {
        var scene = CreateScene();
        scene.Layer.CameraManager.Edits.AddItem(typeof(Camera));

        var filter = GroupOf(scene.Tree.Adds.GetAddGroups(Scene.Rows<CamerasGroup>(scene.LayerNode)[0]), "Filter");

        Assert.All(filter.Items, item => Assert.True(item.Enabled));
        Assert.All(filter.Leaves, item => Assert.Same(scene.Layer.TextureModifierManager, item.Places.Default!.Place.List));
    }

    private static readonly string[] AllContent = ["Entity", "Fullscreen Quad", "Text", "Camera", "Light"];

    [AvaloniaFact]
    public void GetAddGroups_NoNode_EnablesWhatTheRootStackTakes()
    {
        var scene = CreateScene();

        var groups = scene.Tree.Adds.GetAddGroups(null);

        Assert.Equal(new[] { "Group", "Scene" }, Enabled(groups, "Composable"));
        Assert.Equal(AllContent, Enabled(groups, "Content"));
        Assert.Equal(AddableTypes.ForInterface(typeof(ITextureSource)).Count, EnabledCount(groups, "Texture"));
        Assert.Equal(AddableTypes.ForInterface(typeof(ITextureFilter)).Count, EnabledCount(groups, "Filter"));
        Assert.Empty(Enabled(groups, "Modifier"));
    }

    [AvaloniaFact]
    public void GetAddGroups_ACompositionNode_EnablesWhatItsStackTakesAndTheModifiersOfItsType()
    {
        var scene = CreateScene();

        var groups = scene.Tree.Adds.GetAddGroups(scene.CompositionNode);

        Assert.Equal(new[] { "Group", "Scene" }, Enabled(groups, "Composable"));
        Assert.Equal(AllContent, Enabled(groups, "Content"));
        Assert.Equal(AddableTypes.ForInterface(typeof(ITextureSource)).Count, EnabledCount(groups, "Texture"));
        Assert.Equal(AddableTypes.ForInterface(typeof(ITextureFilter)).Count, EnabledCount(groups, "Filter"));
        Assert.Equal(AddableTypes.ForOwner(typeof(Composition)).Count, EnabledCount(groups, "Modifier"));
    }

    [AvaloniaFact]
    public void GetAddGroups_ALayerNode_EnablesWhatItAndItsStackTakeAndTheModifiersOfItsType()
    {
        var scene = CreateScene();

        var groups = scene.Tree.Adds.GetAddGroups(scene.LayerNode);

        Assert.Equal(new[] { "Group", "Scene" }, Enabled(groups, "Composable"));
        Assert.Equal(AllContent, Enabled(groups, "Content"));
        Assert.Equal(AddableTypes.ForInterface(typeof(ITextureSource)).Count, EnabledCount(groups, "Texture"));
        Assert.Equal(AddableTypes.ForInterface(typeof(ITextureFilter)).Count, EnabledCount(groups, "Filter"));
        Assert.Equal(AddableTypes.ForOwner(typeof(Layer)).Count, EnabledCount(groups, "Modifier"));
    }

    [AvaloniaTheory]
    [InlineData(typeof(Entity), true, true)]
    [InlineData(typeof(FullscreenQuad), true, false)]
    [InlineData(typeof(TextEntity), false, true)]
    public void GetAddGroups_AnEntityNode_EnablesWhatTheEntityOrAParentTakes(Type type, bool textures, bool modifiers)
    {
        var scene = CreateScene();
        scene.Layer.ModelEntityManager.Edits.AddItem(type);
        var entity = Scene.Rows<EntitiesGroup>(scene.LayerNode)[0];

        var groups = scene.Tree.Adds.GetAddGroups(entity);

        Assert.All(GroupOf(groups, "Texture").Leaves, item => Assert.Same(textures ? entity : scene.CompositionNode, item.Places.Default!.Owner));
        Assert.Equal(modifiers, EnabledCount(groups, "Modifier") > 0);
        Assert.Equal(AllContent, Enabled(groups, "Content"));
        Assert.Equal(AddableTypes.ForInterface(typeof(ITextureFilter)).Count, EnabledCount(groups, "Filter"));
    }

    [AvaloniaFact]
    public void GetAddGroups_ACameraOrALightNode_EnablesItsModifiersAndWhatAParentTakes()
    {
        var scene = CreateScene();
        scene.Layer.CameraManager.Edits.AddItem(typeof(Camera));
        scene.Layer.LightManager.Edits.AddItem(typeof(LightEntity));

        foreach (var node in new[] { Scene.Rows<CamerasGroup>(scene.LayerNode)[0], Scene.Rows<LightsGroup>(scene.LayerNode)[0] })
        {
            var groups = scene.Tree.Adds.GetAddGroups(node);

            Assert.True(EnabledCount(groups, "Modifier") > 0);
            Assert.Equal(AddableTypes.ForInterface(typeof(ITextureSource)).Count, EnabledCount(groups, "Texture"));
            Assert.Equal(AddableTypes.ForInterface(typeof(ITextureFilter)).Count, EnabledCount(groups, "Filter"));
            Assert.Equal(AllContent, Enabled(groups, "Content"));
        }
    }

    [AvaloniaFact]
    public void GetAddGroups_AFilterNode_HasNoModulatorGroup()
    {
        var scene = SceneWithContent();
        var filter = Scene.Rows<FiltersGroup>(scene.LayerNode)[0];

        var groups = scene.Tree.Adds.GetAddGroups(filter);

        Assert.DoesNotContain(groups, group => group.Category == TreeCategory.Modulator || group.Header == "Modulator");
    }

    [AvaloniaFact]
    public void GetAddGroups_EveryNode_GivesEveryEnabledEntryAnAction()
    {
        var scene = SceneWithContent();

        foreach (var node in scene.All().Cast<TreeNode?>().Append(null))
            foreach (var item in scene.Tree.Adds.GetAddGroups(node).SelectMany(group => group.Leaves))
                Assert.Equal(item.Enabled, item.Execute is not null);
    }

    [AvaloniaFact]
    public void GetAddGroups_AnEntityOrAFilterNode_OffersAGroupAndASceneAboveItsScene()
    {
        var scene = SceneWithContent();
        var entity = Scene.Rows<EntitiesGroup>(scene.LayerNode)[0];
        var filter = Scene.Rows<FiltersGroup>(scene.LayerNode)[0];

        foreach (var node in new[] { entity, filter })
            Assert.All(GroupOf(scene.Tree.Adds.GetAddGroups(node), "Composable").Items,
                item => Assert.Equal(new ListPlace(scene.A.LayerManager, 0), item.Places.Default!.Place));
    }

    [AvaloniaFact]
    public void GetAddGroups_TheEntries_HaveNoWordAddAndTheirKind()
    {
        var scene = CreateScene();

        var groups = scene.Tree.Adds.GetAddGroups(scene.LayerNode);

        Assert.DoesNotContain(groups.SelectMany(group => group.Leaves), item => item.Header.StartsWith("Add ", StringComparison.Ordinal));
        Assert.Equal(
            [TreeCategory.Entity, TreeCategory.Entity, TreeCategory.Entity, TreeCategory.Camera, TreeCategory.Light,
                TreeCategory.Entity, TreeCategory.Camera, TreeCategory.Light],
            GroupOf(groups, "Content").Items.Select(item => item.Category));
        Assert.Equal(TreeCategory.Entity, GroupOf(groups, "Content").Category);
        Assert.All(GroupOf(groups, "Filter").Items, item => Assert.Equal(TreeCategory.Filter, item.Category));
        Assert.All(GroupOf(groups, "Filter").Leaves, item => Assert.Equal(TreeCategory.Filter, item.Category));
        Assert.All(GroupOf(groups, "Modifier").Items, item => Assert.Equal(TreeCategory.Modifier, item.Category));
        Assert.All(GroupOf(groups, "Texture").Items, item => Assert.Equal(TreeCategory.Texture, item.Category));
    }

    [AvaloniaFact]
    public void Execute_TheEntriesOfALayerNode_AddWhatTheyName()
    {
        var scene = CreateScene();
        var content = GroupOf(scene.Tree.Adds.GetAddGroups(scene.LayerNode), "Content");

        content.Items.Single(item => item.Header == "Camera").Execute!();
        content.Items.Single(item => item.Header == "Entity").Execute!();

        Assert.Single(scene.Layer.CameraManager.ManagerData.Items);
        Assert.Single(scene.Layer.ModelEntityManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Execute_TheEntriesOfTheComposableGroupOnAGroup_AddAGroupAndASceneInsideIt()
    {
        var scene = CreateScene();
        var layers = scene.A.LayerManager.ManagerData.Items.Count;
        var compositions = scene.Project.CompositionManager.ManagerData.Items.Count;
        var groups = scene.Tree.Adds.GetAddGroups(scene.CompositionNode);

        GroupOf(groups, "Composable").Items[0].Execute!();
        GroupOf(groups, "Composable").Items[1].Execute!();

        var items = scene.A.LayerManager.ManagerData.Items;
        Assert.Equal(layers + 2, items.Count);
        Assert.IsType<Layer>(items[0]);
        Assert.Equal(0, Assert.IsType<Composition>(items[1]).SelectedOutput.Value);
        Assert.Equal(compositions, scene.Project.CompositionManager.ManagerData.Items.Count);
    }

    [AvaloniaFact]
    public void Execute_AFilterOnAGroup_AddsTheFilterAtTheTopOfTheStack()
    {
        var scene = CreateScene();

        EntryOf(scene.Tree, scene.CompositionNode, TreeAddIds.ForType(typeof(Blur))).Execute!();

        Assert.IsType<Blur>(scene.A.LayerManager.ManagerData.Items[0]);
        Assert.Empty(scene.A.TextureModifierManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Execute_ATextureAtTheRoot_GivesItOutputOne()
    {
        var scene = CreateScene();

        EntryOf(scene.Tree, null, TreeAddIds.ForType(typeof(Image))).Execute!();

        var texture = Assert.IsType<Image>(scene.Project.CompositionManager.ManagerData.Items[0]);
        Assert.Equal(1, texture.SelectedOutput.Value);
    }

    [AvaloniaFact]
    public void Execute_AnEntityOnAGroup_MakesASceneWithTheEntityInOneUndoStep()
    {
        var scene = CreateScene();
        var layers = scene.A.LayerManager.ManagerData.Items.Count;
        scene.ClearUndo();

        EntryOf(scene.Tree, scene.CompositionNode, TreeAddIds.Entity).Execute!();

        var added = Assert.IsType<Layer>(scene.A.LayerManager.ManagerData.Items[0]);
        Assert.IsType<Entity>(Assert.Single(added.ModelEntityManager.ManagerData.Items));
        Assert.Equal(layers + 1, scene.A.LayerManager.ManagerData.Items.Count);
        Assert.Equal(1, scene.Undo.StepCount);

        scene.Undo.Undo();
        Assert.Equal(layers, scene.A.LayerManager.ManagerData.Items.Count);
    }

    // Planet holds Camera A. Moon holds no camera.
    private static (Scene Scene, Layer Planet, Layer Moon, Camera CameraA) CameraOnPlanet()
    {
        var scene = TreeFixtures.CreateScene([2], fill: shown =>
        {
            var planet = shown.LayerOfA(0);
            shown.LayerOfA(1).Name.Value = "Moon";
            planet.Name.Value = "Planet";
            planet.CameraManager.Edits.AddItem(typeof(Camera));
            ((Camera)planet.CameraManager.ManagerData.Items[0]).Name.Value = "Camera A";
        });
        return (scene, scene.LayerOfA(0), scene.LayerOfA(1), (Camera)scene.LayerOfA(0).CameraManager.ManagerData.Items[0]);
    }

    private static TreeAdd ExistingEntry(ProjectTree tree, TreeNode? node, string id) =>
        GroupOf(tree.Adds.GetAddGroups(node), "Content").Items.Single(item => item.Id == id);

    private static TreeAdd ExistingCameraEntry(ProjectTree tree, TreeNode node, Camera camera) =>
        ExistingEntry(tree, node, TreeAddIds.ExistingCamera).Group!.Items.Single(item => item.Id == TreeAddIds.ForExistingItem(camera));

    [AvaloniaFact]
    public void GetAddGroups_ExistingCameraInChinese_TranslatesOnlyItsDefaultName()
    {
        var (scene, _, _, camera) = CameraOnPlanet();
        string HeaderOfCamera() => scene.Tree.Adds.GetAddGroups(scene.LayerNodeOfA(1))
            .SelectMany(group => group.Items).Single(item => item.Id == TreeAddIds.ExistingCamera)
            .Group!.Items.Single(item => item.Id == TreeAddIds.ForExistingItem(camera)).Header;

        LanguageScope.RunInChinese(() => Assert.Equal("Camera A", HeaderOfCamera()));

        camera.Name.Value = "Camera.001";
        LanguageScope.RunInChinese(() => Assert.Equal("摄像机.001", HeaderOfCamera()));
        Assert.Equal("Camera.001", HeaderOfCamera());
    }

    [AvaloniaFact]
    public void Execute_ExistingCameraOnMoon_PutsCameraAIntoMoonInOneUndoStep()
    {
        var (scene, planet, moon, cameraA) = CameraOnPlanet();
        scene.ClearUndo();

        var entry = ExistingCameraEntry(scene.Tree, scene.LayerNodeOfA(1), cameraA);
        Assert.Equal("Camera A", entry.Header);
        entry.Execute!();

        Assert.Same(cameraA, Assert.Single(moon.CameraManager.ManagerData.Items));
        Assert.Same(cameraA, Assert.Single(planet.CameraManager.ManagerData.Items));
        Assert.Equal(1, scene.Undo.StepCount);
    }

    [AvaloniaFact]
    public void Execute_ExistingCameraOnMoonWithASelectedCamera_PutsCameraAAfterItInOneUndoStep()
    {
        var (scene, _, moon, cameraA) = CameraOnPlanet();
        moon.CameraManager.Edits.AddItem(typeof(Camera));
        var cameraB = moon.CameraManager.ManagerData.Items[0];
        moon.CameraManager.SelectAt(0);
        scene.ClearUndo();

        ExistingCameraEntry(scene.Tree, scene.LayerNodeOfA(1), cameraA).Execute!();

        Assert.Equal(new[] { cameraB, cameraA }, moon.CameraManager.ManagerData.Items);
        Assert.Same(cameraA, moon.CameraManager.ManagerData.SelectedItem);
        Assert.Equal(1, scene.Undo.StepCount);

        scene.Undo.Undo();
        Assert.Same(cameraB, Assert.Single(moon.CameraManager.ManagerData.Items));
        Assert.Same(cameraB, moon.CameraManager.ManagerData.SelectedItem);
    }

    [AvaloniaFact]
    public void GetAddGroups_ExistingCameraOnMoonAfterThePick_NoLongerOffersCameraA()
    {
        var (scene, _, _, cameraA) = CameraOnPlanet();

        ExistingCameraEntry(scene.Tree, scene.LayerNodeOfA(1), cameraA).Execute!();

        foreach (var node in new[] { scene.LayerNodeOfA(0), scene.LayerNodeOfA(1) })
        {
            var entry = ExistingEntry(scene.Tree, node, TreeAddIds.ExistingCamera);
            Assert.True(entry.Enabled);
            Assert.Empty(entry.Group!.Items);
        }
    }

    [AvaloniaFact]
    public void GetAddGroups_ExistingCameraOnANodeWithNoSceneAbove_IsGreyed()
    {
        var (scene, _, _, _) = CameraOnPlanet();

        foreach (var node in new[] { scene.CompositionNode, null })
        {
            var entry = ExistingEntry(scene.Tree, node, TreeAddIds.ExistingCamera);
            Assert.False(entry.Enabled);
            Assert.Empty(entry.Group!.Items);
        }
    }

    [AvaloniaFact]
    public void GetAddGroups_ExistingLightInAProjectWithNoLight_IsGreyed()
    {
        var (scene, _, _, _) = CameraOnPlanet();

        Assert.False(ExistingEntry(scene.Tree, scene.LayerNodeOfA(1), TreeAddIds.ExistingLight).Enabled);
    }

    [AvaloniaFact]
    public void Execute_ExistingCameraOnAFilterOfMoon_PutsCameraAIntoMoon()
    {
        var (scene, _, moon, cameraA) = CameraOnPlanet();
        moon.TextureModifierManager.Edits.AddItem(typeof(Blur));

        ExistingCameraEntry(scene.Tree, scene.Rows<FiltersGroup>(1)[0], cameraA).Execute!();

        Assert.Same(cameraA, Assert.Single(moon.CameraManager.ManagerData.Items));
    }

    // The scene with the focus in the tree panel, as the keys need it.
    private static Scene CreateFocusedScene()
    {
        var scene = TreeFixtures.CreateScene();
        scene.Tree.AttachView(new TreeViewHooks { IsPanelFocused = () => true });
        return scene;
    }

    // The state of the four keys: duplicate, move up, move down, remove.
    private static bool[] KeysEnabled(ProjectTree tree) =>
    [
        tree.ItemCommands.DuplicateItemByKeyCommand.CanExecute(null),
        tree.ItemCommands.MoveItemUpByKeyCommand.CanExecute(null),
        tree.ItemCommands.MoveItemDownByKeyCommand.CanExecute(null),
        tree.ItemCommands.RemoveItemByKeyCommand.CanExecute(null)
    ];

    [Fact]
    public void CanExecute_NothingSelected_EnablesNoKey()
    {
        var scene = CreateFocusedScene();
        scene.Tree.Selection.SelectedNode = null;

        Assert.Equal([false, false, false, false], KeysEnabled(scene.Tree));
    }

    [AvaloniaFact]
    public void Add_WithNothingSelected_AddsACompositionAtTheTop()
    {
        var scene = TreeFixtures.CreateScene();

        EntryOf(scene.Tree, null, TreeAddIds.Composition).Execute!.Invoke();

        var items = scene.Project.CompositionManager.ManagerData.Items;
        Assert.IsType<Composition>(items[0]);
        Assert.Equal(new IControl[] { scene.A, scene.B }, items.Skip(1));
    }

    [Fact]
    public void AddAtTargetCommand_FocusInTheTreePanel_AsksTheViewForTheMenu()
    {
        var scene = TreeFixtures.CreateScene();
        var asked = 0;
        scene.Tree.AttachView(new TreeViewHooks { IsPanelFocused = () => true, AddAtTarget = () => asked++ });

        Assert.True(scene.Tree.ViewCommands.AddAtTargetCommand.CanExecute(null));
        scene.Tree.ViewCommands.AddAtTargetCommand.Execute(null);

        Assert.Equal(1, asked);
        Assert.Equal(2, scene.Project.CompositionManager.ManagerData.Items.Count);
    }

    [Fact]
    public void AddAtTargetCommand_NothingSelected_AddsNothingAtOnce()
    {
        var scene = TreeFixtures.CreateScene();
        scene.Tree.Selection.SelectedNode = null;
        scene.Tree.AttachView(new TreeViewHooks { IsPanelFocused = () => true });

        scene.Tree.ViewCommands.AddAtTargetCommand.Execute(null);

        Assert.Equal(2, scene.Project.CompositionManager.ManagerData.Items.Count);
    }

    [Fact]
    public void AddAtTargetCommand_FocusOutsideTheTreePanel_CannotRun()
    {
        var scene = TreeFixtures.CreateScene();
        scene.Tree.AttachView(new TreeViewHooks { IsPointerOverTree = () => true });

        Assert.False(scene.Tree.ViewCommands.AddAtTargetCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public void Add_WithACompositionSelected_AddsALayerToIt()
    {
        var scene = TreeFixtures.CreateScene();
        scene.Tree.Selection.SelectedNode = scene.Tree.CompositionNodes()[1];

        EntryOf(scene.Tree, scene.Tree.Selection.SelectedNode, TreeAddIds.Layer).Execute!.Invoke();

        Assert.Equal(2, scene.B.LayerManager.ManagerData.Items.Count);
        Assert.Equal(2, scene.A.LayerManager.ManagerData.Items.Count);
    }

    [Fact]
    public void CanExecute_TheFirstAndTheLastComposition_StopsMovesPastTheEdge()
    {
        var scene = CreateFocusedScene();

        scene.Tree.Selection.SelectedNode = scene.Tree.CompositionNodes()[0];
        Assert.Equal([true, false, true, true], KeysEnabled(scene.Tree));

        scene.Tree.Selection.SelectedNode = scene.Tree.CompositionNodes()[1];
        Assert.Equal([true, true, false, true], KeysEnabled(scene.Tree));
    }

    // The entry of the Add panel of a node, by id.
    private static TreeAdd EntryOf(ProjectTree tree, TreeNode? node, string id) =>
        tree.Adds.GetAddGroups(node).SelectMany(group => group.Leaves).Single(item => item.Id == id);

    [AvaloniaFact]
    public void Add_WithALayerSelected_AddsACameraOrALight()
    {
        var scene = TreeFixtures.CreateScene();
        var layer = scene.LayerOfA(0);

        EntryOf(scene.Tree, scene.LayerNodeOfA(0), AddableTypes.ContentEntryOf(typeof(Camera)).Id).Execute!.Invoke();
        EntryOf(scene.Tree, scene.LayerNodeOfA(0), AddableTypes.ContentEntryOf(typeof(LightEntity)).Id).Execute!.Invoke();

        Assert.IsType<Camera>(Assert.Single(layer.CameraManager.ManagerData.Items));
        Assert.IsType<LightEntity>(Assert.Single(layer.LightManager.ManagerData.Items));
    }

    [Fact]
    public void CanExecute_AnEntitySelected_EnablesEveryKey()
    {
        var scene = CreateFocusedScene();
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entities = scene.Rows<EntitiesGroup>(0);

        scene.Tree.Selection.SelectedNode = entities[0];
        Assert.Equal([true, false, true, true], KeysEnabled(scene.Tree));

        scene.Tree.Selection.SelectedNode = entities[1];
        Assert.Equal([true, true, false, true], KeysEnabled(scene.Tree));
    }

    [Fact]
    public void Duplicate_ALayer_PutsTheCopyRightAfterIt()
    {
        var scene = TreeFixtures.CreateScene();
        var original = scene.LayerOfA(0);
        scene.Tree.Selection.SelectedNode = scene.LayerNodeOfA(0);

        scene.Tree.ItemCommands.DuplicateItemCommand.Execute(null);

        Assert.Equal(3, scene.A.LayerManager.ManagerData.Items.Count);
        Assert.Same(original, scene.A.LayerManager.ManagerData.Items[0]);
        Assert.NotSame(original, scene.A.LayerManager.ManagerData.Items[1]);
    }

    [Fact]
    public void MoveDownAndMoveUp_AComposition_MoveIt()
    {
        var scene = TreeFixtures.CreateScene();
        scene.Tree.Selection.SelectedNode = scene.Tree.CompositionNodes()[0];

        scene.Tree.ItemCommands.MoveItemDownByKeyCommand.Execute(null);
        Assert.Equal(new IControl[] { scene.B, scene.A }, scene.Project.CompositionManager.ManagerData.Items);
        Assert.Same(scene.A, scene.Tree.Selection.SelectedNode!.Item);

        scene.Tree.ItemCommands.MoveItemUpByKeyCommand.Execute(null);
        Assert.Equal(new IControl[] { scene.A, scene.B }, scene.Project.CompositionManager.ManagerData.Items);
    }

    [Fact]
    public void Remove_ALayer_TakesItOutOfItsComposition()
    {
        var scene = TreeFixtures.CreateScene();
        var second = scene.LayerOfA(1);
        scene.Tree.Selection.SelectedNode = scene.LayerNodeOfA(0);

        scene.Tree.ItemCommands.RemoveItemByKeyCommand.Execute(null);

        Assert.Equal(new IControl[] { second }, scene.A.LayerManager.ManagerData.Items);
    }

    [Fact]
    public void Select_AnotherNode_RaisesCanExecuteChanged()
    {
        var scene = TreeFixtures.CreateScene();
        var raised = 0;
        scene.Tree.ItemCommands.DuplicateItemCommand.CanExecuteChanged += (_, _) => raised++;

        scene.Tree.Selection.SelectedNode = scene.Tree.CompositionNodes()[0];

        Assert.True(raised > 0);
    }

    [Fact]
    public void CanExecute_AChangeOfTheLists_FollowsTheTree()
    {
        var scene = CreateFocusedScene();
        scene.Tree.Selection.SelectedNode = scene.LayerNodeOfA(0);
        Assert.True(scene.Tree.ItemCommands.MoveItemDownByKeyCommand.CanExecute(null));
        var raised = 0;
        scene.Tree.ItemCommands.DuplicateItemCommand.CanExecuteChanged += (_, _) => raised++;

        // The second layer leaves: the selected layer is now the last one.
        scene.A.LayerManager.Edits.RemoveItem(scene.LayerOfA(1));

        Assert.False(scene.Tree.ItemCommands.MoveItemDownByKeyCommand.CanExecute(null));
        Assert.True(raised > 0);
    }

    [Fact]
    public void CanExecute_TheCursorOnAnotherEntry_FollowsTheCursorEntry()
    {
        var scene = CreateFocusedScene();
        scene.Tree.Selection.SelectedNode = scene.LayerNodeOfA(0);
        var raised = 0;
        scene.Tree.ItemCommands.DuplicateItemCommand.CanExecuteChanged += (_, _) => raised++;

        scene.Tree.Selection.CursorNode = scene.LayerNodeOfA(1);

        Assert.True(raised > 0);
        Assert.Same(scene.LayerNodeOfA(1), scene.Tree.Selection.TargetNode);
        Assert.Equal([true, true, false, true], KeysEnabled(scene.Tree));
    }

    [Fact]
    public void TargetNode_SelectionChanges_FollowsTheSelectedNode()
    {
        var provider = TestServiceProviderFactory.Create();
        var project = provider.GetRequiredService<Project>();
        project.CompositionManager.Edits.AddItem(typeof(Composition));
        var tree = TreeFixtures.CreateTree(provider);

        tree.Selection.SelectedNode = tree.CompositionNodes()[0];

        Assert.Same(tree.CompositionNodes()[0], tree.Selection.TargetNode);
    }
}
