// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Nodes;

public class TreeNodeTests
{
    [Fact]
    public void ToggleExpand_ACardTwice_ClosesAndOpensIt()
    {
        var node = CreateScene().NodeA;
        var before = node.IsExpanded;

        node.ToggleExpand();
        var toggled = node.IsExpanded;
        node.ToggleExpand();

        Assert.Equal(!before, toggled);
        Assert.Equal(before, node.IsExpanded);
    }

    [Fact]
    public void Header_AnEmptyCommitOnANullName_KeepsTheNameAndMakesNoUndoStep()
    {
        var scene = CreateScene();
        scene.A.Name.Value = null;
        scene.ClearUndo();

        scene.NodeA.Header = string.Empty;

        Assert.Null(scene.A.Name.Value);
        Assert.False(scene.Undo.CanUndo);
    }

    [Fact]
    public void IsMutedBySolo_ASoloOnALayer_IsTrueForTheSiblingAndNotForTheSoloedLayer()
    {
        var scene = CreateScene();

        scene.LayerOfA(0).Solo.Value = true;

        Assert.False(scene.LayerNodeOfA(0).IsMutedBySolo);
        Assert.True(scene.LayerNodeOfA(1).IsMutedBySolo);
        Assert.False(scene.LayerNodeOfB(0).IsMutedBySolo);
    }

    [Fact]
    public void IsMutedBySolo_TheSoloCleared_IsFalse()
    {
        var scene = CreateScene();
        scene.LayerOfA(0).Solo.Value = true;

        scene.LayerOfA(0).Solo.Value = false;

        Assert.False(scene.LayerNodeOfA(1).IsMutedBySolo);
    }

    [Fact]
    public void IsMutedBySolo_ASoloOnASibling_RaisesPropertyChanged()
    {
        var scene = CreateScene();
        var node = scene.LayerNodeOfA(1);
        var changed = new List<string?>();
        node.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        scene.LayerOfA(0).Solo.Value = true;

        Assert.Equal(1, changed.Count(name => name == nameof(TreeNode.IsMutedBySolo)));
    }

    [Fact]
    public void IsUnderHiddenParent_TheChildOfAMutedNode_IsTrue()
    {
        var scene = CreateScene(fill: s => AddKinds(s.LayerOfA(1)));
        var entity = scene.Rows<EntitiesGroup>(1)[0];

        scene.LayerOfA(0).Solo.Value = true;

        Assert.True(entity.IsUnderHiddenParent);
        Assert.False(scene.LayerNodeOfA(0).IsUnderHiddenParent);
    }

    [Fact]
    public void IsMutedBySolo_AMutedNode_KeepsItsEyeValue()
    {
        var scene = CreateScene();
        var node = scene.LayerNodeOfA(1);

        scene.LayerOfA(0).Solo.Value = true;

        Assert.True(node.IsMutedBySolo);
        Assert.False(node.IsHidden);
        Assert.False(node.HiddenValue!.Value);
    }

    [Fact]
    public void EntryIconKey_AnItemNode_IsItsIconKey()
    {
        var node = CreateScene().NodeA;

        Assert.Equal(node.IconKey, node.EntryIconKey);
    }

    [Fact]
    public void IndexInOwner_AnItemEntry_GivesItsIndexInTheList()
    {
        var scene = CreateScene();

        Assert.Equal(0, scene.LayerNodeOfA(0).IndexInOwner);
        Assert.Equal(1, scene.LayerNodeOfA(1).IndexInOwner);
    }

    [Fact]
    public void IsInStack_ATextureInACompositionStack_IsTrue()
    {
        var scene = CreateScene(fill: s => s.A.LayerManager.AddItem(typeof(Gradient)));

        var node = Scene.LayersOf(scene.NodeA).Single(child => child.Item is Gradient);

        Assert.True(node.IsInStack);
    }

    [Fact]
    public void IsInStack_ATextureAtTheRoot_IsTrue()
    {
        var scene = CreateScene(fill: s => s.Project.CompositionManager.AddItem(typeof(Gradient)));

        var node = scene.Tree.Roots.Single(child => child.Item is Gradient);

        Assert.True(node.IsInStack);
    }

    [Fact]
    public void IsInStack_ATextureUnderAnEntity_IsFalse()
    {
        var scene = CreateScene(fill: s =>
        {
            AddKinds(s.LayerOfA(0));
            ((Entity)s.LayerOfA(0).ModelEntityManager.ManagerData.Items[0]).Texture.DiffuseTexture.TextureManager.AddItem(typeof(Gradient));
        });
        var entity = scene.Rows<EntitiesGroup>(0)[0];

        var node = entity.Rows<TexturesGroup>().Single(child => child.Item is Gradient);

        Assert.False(node.IsInStack);
    }

    [Fact]
    public void IsInStack_ALayer_IsTrue()
    {
        var scene = CreateScene();

        Assert.True(scene.LayerNodeOfA(0).IsInStack);
    }

    [Fact]
    public void Children_AnAddInTheSecondListOfAnEntry_GoesAfterTheRowsOfTheFirstList()
    {
        var scene = CreateScene(fill: s => AddEntitiesAndCameras(s.Layer));
        using var entry = EntryOfEntitiesAndCameras(scene);

        scene.Layer.CameraManager.AddItem(typeof(Camera));

        Assert.Equal(EntitiesThenCameras(scene.Layer), entry.Children.Select(child => child.Item));
        Assert.Same(entry.Lists[1], entry.Children[^1].List);
    }

    [Fact]
    public void Children_ARemoveInTheSecondList_RemovesOnlyItsRow()
    {
        var scene = CreateScene(fill: s => AddEntitiesAndCameras(s.Layer));
        using var entry = EntryOfEntitiesAndCameras(scene);
        var cameras = scene.Layer.CameraManager;

        cameras.RemoveItem(cameras.ManagerData.Items[0]);

        Assert.Equal(EntitiesThenCameras(scene.Layer), entry.Children.Select(child => child.Item));
        Assert.Equal(3, entry.Children.Count);
    }

    [Fact]
    public void Children_AMoveInTheSecondListAndItsUndo_KeepTheRowsOfTheFirstList()
    {
        var scene = CreateScene(fill: s => AddEntitiesAndCameras(s.Layer));
        using var entry = EntryOfEntitiesAndCameras(scene);
        var before = EntitiesThenCameras(scene.Layer);
        var cameras = scene.Layer.CameraManager;

        cameras.MoveItemTo(cameras.ManagerData.Items[1], 0);
        var moved = entry.Children.Select(child => child.Item).ToArray();
        scene.Undo.Undo();

        Assert.Equal([before[0], before[1], before[3], before[2]], moved);
        Assert.Equal(before, entry.Children.Select(child => child.Item));
    }

    [Fact]
    public void BadgesIsOpen_AFilterAddedToALiveTree_IsFalseAndTheEntryStaysExpanded()
    {
        var scene = CreateScene();

        scene.Layer.TextureModifierManager.AddItem(typeof(Blur));

        var blur = Assert.Single(scene.Rows<FiltersGroup>(0));
        Assert.Empty(blur.Children);
        Assert.True(blur.IsExpanded);
        Assert.False(blur.Badges.IsOpen);
    }

    [Fact]
    public void BadgesIsOpen_TheFirstChildAddedAndTheLastRemoved_FollowsTheChildren()
    {
        var scene = CreateScene();
        var layer = scene.LayerNodeOfA(0);
        Assert.True(layer.IsExpanded);
        Assert.False(layer.Badges.IsOpen);

        scene.Layer.TextureModifierManager.AddItem(typeof(Blur));
        Assert.True(layer.Badges.IsOpen);

        scene.Layer.TextureModifierManager.RemoveItem(scene.Layer.TextureModifierManager.ManagerData.Items[0]);
        Assert.False(layer.Badges.IsOpen);
        Assert.True(layer.IsExpanded);
    }

    [Fact]
    public void BadgesIsOpen_AnEntryWithChildren_FollowsIsExpanded()
    {
        var node = CreateScene().NodeA;
        Assert.True(node.Badges.IsOpen);

        node.IsExpanded = false;
        Assert.False(node.Badges.IsOpen);

        node.IsExpanded = true;
        Assert.True(node.Badges.IsOpen);
    }

    [Fact]
    public void BadgesIsOpen_ALoadedProject_IsFalseForEveryLoadedEntry()
    {
        var scene = CreateScene(fill: s => AddKinds(s.Layer));

        scene.Project.ApplySnapshot((ProjectModel)scene.Project.ToModel());

        var loaded = TreeTestScreen.All(scene.Tree.CompositionNodes()).ToList();
        Assert.Contains(loaded, node => node.Item is Blur);
        Assert.All(loaded, node => Assert.False(node.IsExpanded));
        Assert.All(loaded, node => Assert.False(node.Badges.IsOpen));
    }

    [Fact]
    public void BadgesShowsMissingSign_AnImageWithNoFile_IsTrueWhenOpenAndWhenClosed()
    {
        var scene = CreateScene(fill: s => s.A.LayerManager.AddItem(typeof(Image)));
        var node = Scene.LayersOf(scene.NodeA).Single(child => child.Item is Image);
        ((Image)node.Item!).TextureModifierManager.AddItem(typeof(Blur));

        ((Image)node.Item!).AssetSelector.FilePath.Value = "missing.png";
        Assert.True(node.Badges.IsOpen);
        Assert.True(node.Badges.ShowsMissingSign);

        node.IsExpanded = false;
        Assert.True(node.Badges.ShowsMissingSign);
    }

    // A in a stack holds an image. The image has no filter yet.
    private static (Scene Scene, TreeNode Image) WithAnImageInTheStack()
    {
        var scene = CreateScene(fill: s => s.A.LayerManager.AddItem(typeof(Image)));
        return (scene, Scene.LayersOf(scene.NodeA).Single(child => child.Item is Image));
    }

    [Fact]
    public void SceneRow_ATextureWithTwoFilters_ShowsTheFilterRowsAndNoOtherRow()
    {
        var (_, image) = WithAnImageInTheStack();
        var filters = ((Image)image.Item!).TextureModifierManager;

        filters.AddItem(typeof(Blur));
        filters.AddItem(typeof(Blur));

        Assert.Null(image.SceneRow);
        Assert.Equal(filters.ManagerData.Items.ToArray(), ItemsOf(image.Children));
        Assert.All(image.Children, child => Assert.Same(filters, child.Owner));
    }

    [Fact]
    public void SceneRow_TheLastFilterOfATextureRemovedTwice_LeavesOnlyTheFilterRowEachTime()
    {
        var (_, image) = WithAnImageInTheStack();
        var filters = ((Image)image.Item!).TextureModifierManager;

        for (var i = 0; i < 2; i++)
        {
            filters.AddItem(typeof(Blur));
            Assert.Null(image.SceneRow);
            Assert.Equal(filters.ManagerData.Items.ToArray(), ItemsOf(image.Children));
            filters.RemoveItem(filters.ManagerData.Items[0]);

            Assert.Null(image.SceneRow);
            Assert.Empty(image.Children);
        }
    }

    // A layer with an entity, a camera, a light and a modifier. The layer has no filter yet.
    private static Scene WithALayerOfEveryKind() => CreateScene(fill: s =>
    {
        s.Layer.ModelEntityManager.AddItem(typeof(Entity));
        s.Layer.CameraManager.AddItem(typeof(Camera));
        s.Layer.LightManager.AddItem(typeof(CMiX.Core.Rendering.Lights.LightEntity));
        s.Layer.ModifierManager.AddItem(typeof(CMiX.Core.Modulation.Modifiers.TranslateModifier));
    });

    private static IControl[] ItemsOf(IEnumerable<TreeNode> rows) => rows.Select(row => row.Item!).ToArray();

    [Fact]
    public void SceneRow_ALayerWithAFilter_HoldsTheEntitiesTheCamerasAndTheLightsAfterTheModifiers()
    {
        var scene = WithALayerOfEveryKind();
        var layer = scene.Layer;

        layer.TextureModifierManager.AddItem(typeof(Blur));

        var node = scene.LayerNode;
        var row = node.SceneRow!;
        Assert.Equal(TreeNode.SceneRowHeader, row.Header);
        Assert.Equal(3, node.Children.Count);
        Assert.IsType<Blur>(node.Children[0].Item);
        Assert.Same(layer.ModifierManager.ManagerData.Items[0], node.Children[1].Item);
        Assert.Same(row, node.Children[2]);
        Assert.Equal(
            [layer.ModelEntityManager.ManagerData.Items[0], layer.CameraManager.ManagerData.Items[0], layer.LightManager.ManagerData.Items[0]],
            ItemsOf(row.Children));
        Assert.All(row.Children, child => Assert.Same(row, child.Parent));
        Assert.Same(layer.ModelEntityManager, row.ListToHide);
        Assert.Same(layer, row.InspectorContent);
    }

    [Fact]
    public void SceneRow_TheFilterOfALayerRemovedTwice_PutsTheRowsBackInTheOrderOfTheListsAndKeepsTheirOpenState()
    {
        var scene = WithALayerOfEveryKind();
        var layer = scene.Layer;
        var before = ItemsOf(scene.LayerNode.Children);

        for (var i = 0; i < 2; i++)
        {
            layer.TextureModifierManager.AddItem(typeof(Blur));
            scene.LayerNode.SceneRow!.Children[0].IsExpanded = false;
            layer.TextureModifierManager.RemoveItem(layer.TextureModifierManager.ManagerData.Items[0]);

            Assert.Null(scene.LayerNode.SceneRow);
            Assert.Equal(before, ItemsOf(scene.LayerNode.Children));
            Assert.False(scene.LayerNode.Children[0].IsExpanded);
            scene.LayerNode.Children[0].IsExpanded = true;
        }
    }

    [Fact]
    public void IsHidden_TheEntitiesOfASceneRowHidden_IsTrueForTheRowAndGreysTheRowsUnderIt()
    {
        var scene = WithALayerOfEveryKind();
        scene.Layer.TextureModifierManager.AddItem(typeof(Blur));
        var row = scene.LayerNode.SceneRow!;

        row.ListToHide!.Hidden.Value = true;

        Assert.True(scene.Layer.ModelEntityManager.Hidden.Value);
        Assert.True(row.IsHidden);
        Assert.All(row.Children, child => Assert.True(child.IsUnderHiddenParent));
        Assert.All(row.Children, child => Assert.False(child.IsHidden));
        Assert.False(scene.LayerNode.Children[0].IsUnderHiddenParent);
    }

    [Fact]
    public void IsUnderHiddenParent_TheSceneRowHiddenTwice_GreysTheEntityTheCameraAndTheLightEachTime()
    {
        var scene = WithALayerOfEveryKind();
        scene.Layer.TextureModifierManager.AddItem(typeof(Blur));
        var row = scene.LayerNode.SceneRow!;

        for (var i = 0; i < 2; i++)
        {
            row.ListToHide!.Hidden.Value = true;
            Assert.Equal(3, row.Children.Count);
            Assert.All(row.Children, child => Assert.True(child.IsUnderHiddenParent));

            row.ListToHide!.Hidden.Value = false;
            Assert.All(row.Children, child => Assert.False(child.IsUnderHiddenParent));
        }
    }

    [Fact]
    public void KindCounts_AClosedLayerWithASceneRow_CountsTheRowsUnderTheRowAndNotTheRow()
    {
        var scene = WithALayerOfEveryKind();
        scene.Layer.TextureModifierManager.AddItem(typeof(Blur));
        scene.LayerNode.IsExpanded = false;

        var kinds = scene.LayerNode.Badges.KindCounts.Select(count => (count.Category, count.Count)).ToArray();

        Assert.Equal(
            [(TreeCategory.Filter, 1), (TreeCategory.Modifier, 1), (TreeCategory.Entity, 1), (TreeCategory.Camera, 1), (TreeCategory.Light, 1)],
            kinds);
    }
}
