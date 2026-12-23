// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tree.Entries;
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
    public void EntryIconKey_AGroupNode_IsTheFolder()
    {
        var group = Scene.LayersOf(CreateScene().NodeA);

        Assert.NotEqual(TreeEntryIcons.GroupKey, group.IconKey);
        Assert.Equal(TreeEntryIcons.GroupKey, group.EntryIconKey);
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
        var entity = scene.Group<EntitiesGroup>(1).Children[0];

        scene.LayerOfA(0).Solo.Value = true;

        Assert.True(entity.IsUnderHiddenParent);
        Assert.False(scene.Group<EntitiesGroup>(0).IsUnderHiddenParent);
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

        var node = Scene.LayersOf(scene.NodeA).Children.Single(child => child.Item is Gradient);

        Assert.True(node.IsInStack);
    }

    [Fact]
    public void IsInStack_ATextureAtTheRoot_IsTrue()
    {
        var scene = CreateScene(fill: s => s.Project.CompositionManager.AddItem(typeof(Gradient)));

        var node = scene.Tree.Roots.Single(root => root.Group is CompositionsGroup).Children.Single(child => child.Item is Gradient);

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
        var entity = scene.Group<EntitiesGroup>(0).Children[0];

        var node = entity.Children.Single(group => group.Group is TexturesGroup).Children.Single(child => child.Item is Gradient);

        Assert.False(node.IsInStack);
    }

    [Fact]
    public void IsInStack_ALayerAndAGroupEntry_IsTrueForTheLayerAndFalseForTheGroup()
    {
        var scene = CreateScene();

        Assert.True(scene.LayerNodeOfA(0).IsInStack);
        Assert.False(Scene.LayersOf(scene.NodeA).IsInStack);
    }

    [Fact]
    public void IndexInOwner_AGroupEntry_GivesMinusOne()
    {
        var group = Scene.LayersOf(CreateScene().NodeA);

        Assert.Equal(-1, group.IndexInOwner);
    }
}
