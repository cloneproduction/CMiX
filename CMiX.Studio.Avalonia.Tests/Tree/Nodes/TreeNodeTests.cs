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

        Assert.False(scene.LayerNodeOfA(0).Visibility.IsMutedBySolo);
        Assert.True(scene.LayerNodeOfA(1).Visibility.IsMutedBySolo);
        Assert.False(scene.LayerNodeOfB(0).Visibility.IsMutedBySolo);
    }

    [Fact]
    public void IsMutedBySolo_TheSoloCleared_IsFalse()
    {
        var scene = CreateScene();
        scene.LayerOfA(0).Solo.Value = true;

        scene.LayerOfA(0).Solo.Value = false;

        Assert.False(scene.LayerNodeOfA(1).Visibility.IsMutedBySolo);
    }

    [Fact]
    public void IsMutedBySolo_ASoloOnASibling_RaisesPropertyChanged()
    {
        var scene = CreateScene();
        var node = scene.LayerNodeOfA(1);
        var changed = new List<string?>();
        node.Visibility.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        scene.LayerOfA(0).Solo.Value = true;

        Assert.Equal(1, changed.Count(name => name == nameof(TreeNodeVisibility.IsMutedBySolo)));
    }

    [Fact]
    public void Visibility_ARemovedLayer_DoesNotFollowItsEyeOrASolo()
    {
        var scene = CreateScene();
        var node = scene.LayerNodeOfA(1);
        var layer = scene.LayerOfA(1);
        scene.A.LayerManager.RemoveItem(layer);
        var changed = new List<string?>();
        node.Visibility.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        layer.Hidden.Value = true;
        scene.LayerOfA(0).Solo.Value = true;

        Assert.Empty(changed);
    }

    [Fact]
    public void IsUnderHiddenParent_TheChildOfAMutedNode_IsTrue()
    {
        var scene = CreateScene(fill: s => AddKinds(s.LayerOfA(1)));
        var entity = scene.Rows<EntitiesGroup>(1)[0];

        scene.LayerOfA(0).Solo.Value = true;

        Assert.True(entity.Visibility.IsUnderHiddenParent);
        Assert.False(scene.LayerNodeOfA(0).Visibility.IsUnderHiddenParent);
    }

    [Fact]
    public void IsMutedBySolo_AMutedNode_KeepsItsEyeValue()
    {
        var scene = CreateScene();
        var node = scene.LayerNodeOfA(1);

        scene.LayerOfA(0).Solo.Value = true;

        Assert.True(node.Visibility.IsMutedBySolo);
        Assert.False(node.Visibility.IsHidden);
        Assert.False(node.Visibility.HiddenValue!.Value);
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
    public void Children_TheOnlyRowRemovedWhileSelected_TheSelectionLeavesItBeforeItGoes()
    {
        var scene = CreateScene([1]);
        var row = scene.LayerNodeOfA(0);
        scene.Tree.Selection.SelectedNode = row;
        var selectedAtRemoval = new List<TreeNode?>();
        scene.NodeA.Children.CollectionChanged += (_, _) => selectedAtRemoval.Add(scene.Tree.Selection.SelectedNode);

        scene.A.LayerManager.RemoveItem(scene.LayerOfA(0));

        Assert.NotSame(row, Assert.Single(selectedAtRemoval));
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
    public void Children_AResetOfTheFirstList_KeepsTheRowsOfTheSecondList()
    {
        var scene = CreateScene(fill: s => AddEntitiesAndCameras(s.Layer));
        using var entry = EntryOfEntitiesAndCameras(scene);
        var cameras = entry.Children.Skip(2).ToArray();

        scene.Layer.ModelEntityManager.ManagerData.Items.Clear();

        Assert.Equal(cameras, entry.Children);
    }

    [Fact]
    public void Children_AnItemOfTheFirstListReplaced_ChangesOnlyItsRow()
    {
        var scene = CreateScene(fill: s => AddEntitiesAndCameras(s.Layer));
        using var entry = EntryOfEntitiesAndCameras(scene);
        var cameras = entry.Children.Skip(2).ToArray();
        var entities = scene.Layer.ModelEntityManager.ManagerData.Items;
        var first = entities[0];
        entities.RemoveAt(0);

        entities[0] = first;

        Assert.Same(first, entry.Children[0].Item);
        Assert.Equal(cameras, entry.Children.Skip(1));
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
    public void Children_ATextureWithTwoFilters_AreTheFilterRowsAndNoOtherRow()
    {
        var (_, image) = WithAnImageInTheStack();
        var filters = ((Image)image.Item!).TextureModifierManager;

        filters.AddItem(typeof(Blur));
        filters.AddItem(typeof(Blur));

        Assert.Equal(filters.ManagerData.Items.ToArray(), ItemsOf(image.Children));
        Assert.All(image.Children, child => Assert.Same(filters, child.Owner));
    }

    [Fact]
    public void Children_TheLastFilterOfATextureRemovedTwice_AreOnlyTheFilterRowEachTime()
    {
        var (_, image) = WithAnImageInTheStack();
        var filters = ((Image)image.Item!).TextureModifierManager;

        for (var i = 0; i < 2; i++)
        {
            filters.AddItem(typeof(Blur));
            Assert.Equal(filters.ManagerData.Items.ToArray(), ItemsOf(image.Children));
            filters.RemoveItem(filters.ManagerData.Items[0]);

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
    public void Children_ASceneWithAFilter_AreTheFilterThenTheEntityThenTheCameraThenTheLightThenTheModifier()
    {
        var scene = WithALayerOfEveryKind();
        var layer = scene.Layer;

        layer.TextureModifierManager.AddItem(typeof(Blur));

        var node = scene.LayerNode;
        Assert.Equal(
            [
                layer.TextureModifierManager.ManagerData.Items[0],
                layer.ModelEntityManager.ManagerData.Items[0],
                layer.CameraManager.ManagerData.Items[0],
                layer.LightManager.ManagerData.Items[0],
                layer.ModifierManager.ManagerData.Items[0],
            ],
            ItemsOf(node.Children));
        Assert.All(node.Children, child => Assert.Same(node, child.Parent));
        Assert.Same(layer, node.InspectorContent);
    }

    [Fact]
    public void Children_AFilterOfASceneAddedAndRemovedTwice_KeepTheRowsOfTheContentAndTheirOpenState()
    {
        var scene = WithALayerOfEveryKind();
        var layer = scene.Layer;
        var node = scene.LayerNode;
        var content = node.Children.ToArray();
        content[0].IsExpanded = false;

        for (var i = 0; i < 2; i++)
        {
            layer.TextureModifierManager.AddItem(typeof(Blur));
            Assert.IsType<Blur>(node.Children[0].Item);
            Assert.Equal(content, node.Children.Skip(1));
            Assert.False(content[0].IsExpanded);
            Assert.True(content[1].IsExpanded);

            layer.TextureModifierManager.RemoveItem(layer.TextureModifierManager.ManagerData.Items[0]);
            Assert.Equal(content, node.Children);
            Assert.False(content[0].IsExpanded);
            Assert.True(content[1].IsExpanded);
        }
    }

    [Fact]
    public void IsUnderHiddenParent_ASceneWithAFilterHiddenTwice_GreysEveryRowUnderItEachTime()
    {
        var scene = WithALayerOfEveryKind();
        scene.Layer.TextureModifierManager.AddItem(typeof(Blur));
        var node = scene.LayerNode;

        for (var i = 0; i < 2; i++)
        {
            scene.Layer.Hidden.Value = true;
            Assert.True(node.Visibility.IsHidden);
            Assert.Equal(5, node.Children.Count);
            Assert.All(node.Children, child => Assert.True(child.Visibility.IsUnderHiddenParent));
            Assert.All(node.Children, child => Assert.False(child.Visibility.IsHidden));

            scene.Layer.Hidden.Value = false;
            Assert.All(node.Children, child => Assert.False(child.Visibility.IsUnderHiddenParent));
        }
    }

    [Fact]
    public void KindCounts_AClosedSceneWithAFilter_CountsEveryRowUnderIt()
    {
        var scene = WithALayerOfEveryKind();
        scene.Layer.TextureModifierManager.AddItem(typeof(Blur));
        scene.LayerNode.IsExpanded = false;

        var kinds = scene.LayerNode.Badges.KindCounts.Select(count => (count.Category, count.Count)).ToArray();

        Assert.Equal(
            [(TreeCategory.Filter, 1), (TreeCategory.Entity, 1), (TreeCategory.Camera, 1), (TreeCategory.Light, 1), (TreeCategory.Modifier, 1)],
            kinds);
    }
}
