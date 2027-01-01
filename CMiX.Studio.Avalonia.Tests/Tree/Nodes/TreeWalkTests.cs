// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Nodes;

// The walks over the entries of the tree.
public class TreeWalkTests
{
    private readonly Scene scene = CreateScene([2], s => s.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity)));

    [Fact]
    public void IsInTree_ANodeOfTheProject_IsTrue()
    {
        Assert.True(TreeWalk.IsInTree(scene.NodeA));
        Assert.True(TreeWalk.IsInTree(scene.Rows<EntitiesGroup>(0)[0]));
    }

    [Fact]
    public void IsInTree_ANodeUnderARemovedParent_IsFalse()
    {
        var layer = scene.LayerNode;
        var entity = scene.Rows<EntitiesGroup>(0)[0];

        scene.A.LayerManager.Edits.RemoveItem(layer.Item!);

        Assert.False(TreeWalk.IsInTree(layer));
        Assert.False(TreeWalk.IsInTree(entity));
        Assert.True(TreeWalk.IsInTree(scene.NodeA));
    }
}
