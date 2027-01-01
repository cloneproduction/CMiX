using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Badges;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;
using Project = CMiX.Core.Compositing.Project;

namespace CMiX.Studio.Avalonia.Tests.Tree.Nodes;

// An entry knows what it holds, by kind, so a collapsed entry can tell the user.
public class ProjectTreeKindCountsTests
{
    // A composition with two layers. The first layer has two entities, one filter and three modifiers.
    private static Scene CreateScene() => TreeFixtures.CreateScene([2], scene => AddKinds(scene.Layer));

    [Fact]
    public void KindCounts_ALayer_CountsItsItemsByKindInTheOrderOfItsEntries()
    {
        var scene = CreateScene();

        Assert.Equal(
            [new KindCount(TreeCategory.Filter, 1), new KindCount(TreeCategory.Entity, 2), new KindCount(TreeCategory.Modifier, 3)],
            scene.LayerNode.Badges.KindCounts);
        Assert.True(scene.LayerNode.Badges.HasKindCounts);
    }

    [Fact]
    public void KindCounts_AComposition_CountsItsLayers()
    {
        var scene = CreateScene();

        Assert.Equal([new KindCount(TreeCategory.Layer, 2)], scene.CompositionNode.Badges.KindCounts);
    }

    [Fact]
    public void KindCounts_AnEmptyEntry_IsEmpty()
    {
        var scene = CreateScene();
        var secondLayer = scene.LayerNodeOfA(1);

        Assert.Empty(secondLayer.Badges.KindCounts);
        Assert.False(secondLayer.Badges.HasKindCounts);
    }

    [Fact]
    public void Change_TheLists_UpdatesTheCountsOfTheParents()
    {
        var scene = CreateScene();
        var changes = new List<string?>();
        scene.LayerNode.Badges.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        scene.Layer.CameraManager.Edits.AddItem(typeof(CMiX.Core.Rendering.Cameras.Camera));

        Assert.Contains(nameof(BadgesState.KindCounts), changes);
        Assert.Contains(new KindCount(TreeCategory.Camera, 1), scene.LayerNode.Badges.KindCounts);

        scene.Layer.ModelEntityManager.Edits.RemoveItem(scene.Layer.ModelEntityManager.ManagerData.Items[0]);
        Assert.Contains(new KindCount(TreeCategory.Entity, 1), scene.LayerNode.Badges.KindCounts);

        scene.Layer.ModelEntityManager.ClearItems();
        Assert.DoesNotContain(scene.LayerNode.Badges.KindCounts, count => count.Category == TreeCategory.Entity);
    }

    [Fact]
    public void ShowCounts_AnEntry_IsTrueOnlyWhenCollapsedAndNotEmpty()
    {
        var scene = CreateScene();
        var changes = new List<string?>();
        scene.LayerNode.Badges.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        Assert.False(scene.LayerNode.Badges.ShowsKindCounts);

        scene.LayerNode.IsExpanded = false;
        Assert.True(scene.LayerNode.Badges.ShowsKindCounts);
        Assert.Contains(nameof(BadgesState.ShowsKindCounts), changes);

        var empty = scene.LayerNodeOfA(1);
        empty.IsExpanded = false;
        Assert.False(empty.Badges.ShowsKindCounts);
    }

    [Fact]
    public void HasHiddenEntries_AnEntityHiddenAndShown_FollowsInEveryEntryAboveIt()
    {
        var scene = CreateScene();
        var entity = (IPrefab)scene.Layer.ModelEntityManager.ManagerData.Items[0];

        entity.Hidden.Value = true;
        Assert.True(scene.LayerNode.Badges.HasHiddenEntries);
        Assert.True(scene.CompositionNode.Badges.HasHiddenEntries);

        entity.Hidden.Value = false;
        Assert.False(scene.LayerNode.Badges.HasHiddenEntries);
        Assert.False(scene.CompositionNode.Badges.HasHiddenEntries);
    }

    [Fact]
    public void Add_ALayerToTheComposition_ChangesItsCount()
    {
        var scene = CreateScene();
        var changes = new List<string?>();
        scene.CompositionNode.Badges.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        scene.Composition.LayerManager.Edits.AddItem(typeof(Layer));

        Assert.Contains(nameof(BadgesState.HasKindCounts), changes);
        Assert.Equal(new KindCount(TreeCategory.Layer, 3), scene.CompositionNode.Badges.KindCounts.Single());
    }

    [Fact]
    public void KindCounts_AfterAChildIsAdded_CountsTheNewChild()
    {
        var scene = CreateScene();

        scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));

        Assert.Contains(new KindCount(TreeCategory.Entity, 3), scene.LayerNode.Badges.KindCounts);
    }

    private static void AddModulators(IControl item, int count)
    {
        for (var i = 0; i < count; i++)
            ((IModulatable)item).ModulatorManager.Edits.AddItem(typeof(LFOModulator));
    }

    private static TreeNode FilterNode(Scene scene) => Scene.Rows<FiltersGroup>(scene.LayerNode)[0];

    [Fact]
    public void KindCounts_AFilterWithTwoModulators_FollowsTheListOfTheModulators()
    {
        var scene = CreateScene();
        var node = FilterNode(scene);
        var manager = ((IModulatable)node.Item!).ModulatorManager;
        Assert.Empty(node.Badges.KindCounts);

        AddModulators(node.Item!, 2);
        Assert.Equal([new KindCount(TreeCategory.Modulator, 2)], node.Badges.KindCounts);

        AddModulators(node.Item!, 1);
        Assert.Equal([new KindCount(TreeCategory.Modulator, 3)], node.Badges.KindCounts);

        manager.Edits.RemoveItem(manager.ManagerData.Items[0]);
        Assert.Equal([new KindCount(TreeCategory.Modulator, 2)], node.Badges.KindCounts);

        manager.ClearItems();
        Assert.Empty(node.Badges.KindCounts);
    }

    [Fact]
    public void KindCounts_AModifierWithAModulator_CountsIt()
    {
        var scene = CreateScene();
        var node = Scene.Rows<ModifiersGroup>(scene.LayerNode)[0];

        AddModulators(node.Item!, 1);

        Assert.Equal([new KindCount(TreeCategory.Modulator, 1)], node.Badges.KindCounts);
    }

    [Fact]
    public void KindCounts_AModulatorOnAFilter_StaysOnTheEntryOfTheFilter()
    {
        var scene = CreateScene();
        var node = FilterNode(scene);
        var layerCounts = scene.LayerNode.Badges.KindCounts.ToList();

        AddModulators(node.Item!, 2);

        Assert.Equal(layerCounts, scene.LayerNode.Badges.KindCounts);
        Assert.All(
            scene.All().Where(entry => !ReferenceEquals(entry, node)),
            entry => Assert.DoesNotContain(entry.Badges.KindCounts, count => count.Category == TreeCategory.Modulator));
    }

    [Fact]
    public void KindCounts_ATextureWithAFilterAndModulators_ShowsTheFilterThenTheModulators()
    {
        var scene = TreeFixtures.CreateScene([1], s =>
        {
            s.Composition.LayerManager.Edits.AddItem(typeof(Gradient));
            var gradient = (Gradient)s.Composition.LayerManager.ManagerData.Items.Single(item => item is Gradient);
            gradient.TextureModifierManager.Edits.AddItem(typeof(Blur));
            AddModulators(gradient, 2);
        });
        var node = scene.All().Single(entry => entry.Item is Gradient);

        Assert.Equal([new KindCount(TreeCategory.Filter, 1), new KindCount(TreeCategory.Modulator, 2)], node.Badges.KindCounts);
        Assert.False(node.Badges.ShowsKindCounts);

        node.IsExpanded = false;
        Assert.True(node.Badges.ShowsKindCounts);
    }

    [Fact]
    public void KindCounts_ALoadedProject_CountsTheModulators()
    {
        var scene = CreateScene();
        AddModulators(FilterNode(scene).Item!, 2);

        scene.Project.ApplySnapshot((ProjectModel)scene.Project.ToModel());

        var badges = scene.All().Single(entry => entry.Item is Blur).Badges;
        Assert.Equal([new KindCount(TreeCategory.Modulator, 2)], badges.KindCounts);
        Assert.True(badges.ShowsKindCounts);
        Assert.Equal([new KindCount(TreeCategory.Modulator, 2)], CreateTreeEntryOfBlur(scene).Badges.KindCounts);
    }

    // The entry in a new tree, made after the modulators.
    private static TreeNode CreateTreeEntryOfBlur(Scene scene) =>
        TreeTestScreen.All(CreateTree(scene.Provider).Roots).Single(entry => entry.Item is Blur);

    [Fact]
    public void KindCounts_AfterTheFilterIsRemoved_DoNotFollowItsModulators()
    {
        var scene = CreateScene();
        var node = FilterNode(scene);
        var filter = node.Item!;
        AddModulators(filter, 1);
        scene.Layer.TextureModifierManager.Edits.RemoveItem(filter);
        var changes = new List<string?>();
        node.Badges.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        ((IModulatable)filter).ModulatorManager.ManagerData.Items.Clear();

        Assert.Empty(changes);
        Assert.Equal([new KindCount(TreeCategory.Modulator, 1)], node.Badges.KindCounts);
    }

    [Fact]
    public void ShowsKindCounts_AModulatorOnAFilterAddedToALiveTree_IsTrueAndTheEntryStaysExpanded()
    {
        var scene = TreeFixtures.CreateScene();
        scene.Layer.TextureModifierManager.Edits.AddItem(typeof(Blur));
        var node = FilterNode(scene);
        var wasExpanded = node.IsExpanded;

        AddModulators(node.Item!, 1);

        Assert.True(node.Badges.ShowsKindCounts);
        Assert.Equal(wasExpanded, node.IsExpanded);
    }

    [AvaloniaTheory]
    [InlineData(TreeCategory.Composition, 1, "1 Group")]
    [InlineData(TreeCategory.Composition, 4, "4 Groups")]
    [InlineData(TreeCategory.Layer, 1, "1 Scene")]
    [InlineData(TreeCategory.Layer, 4, "4 Scenes")]
    [InlineData(TreeCategory.Entity, 1, "1 Entity")]
    [InlineData(TreeCategory.Entity, 2, "2 Entities")]
    [InlineData(TreeCategory.Camera, 1, "1 Camera")]
    [InlineData(TreeCategory.Camera, 3, "3 Cameras")]
    [InlineData(TreeCategory.Light, 1, "1 Light")]
    [InlineData(TreeCategory.Light, 2, "2 Lights")]
    [InlineData(TreeCategory.Texture, 1, "1 Texture")]
    [InlineData(TreeCategory.Texture, 2, "2 Textures")]
    [InlineData(TreeCategory.Filter, 1, "1 Filter")]
    [InlineData(TreeCategory.Filter, 5, "5 Filters")]
    [InlineData(TreeCategory.Modifier, 1, "1 Modifier")]
    [InlineData(TreeCategory.Modifier, 3, "3 Modifiers")]
    [InlineData(TreeCategory.Modulator, 1, "1 Modulator")]
    [InlineData(TreeCategory.Modulator, 2, "2 Modulators")]
    public void Describe_ACount_GivesTheNumberAndTheNameOfTheKind(TreeCategory category, int count, string expected)
    {
        Assert.Equal(expected, new KindCount(category, count).Description);
    }
}
