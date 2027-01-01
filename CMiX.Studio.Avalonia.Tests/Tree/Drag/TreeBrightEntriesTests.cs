// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using static CMiX.Studio.Avalonia.Tests.Support.TreeScenes;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Tree.Drag;

public class TreeBrightEntriesTests
{
    private readonly TreeDropRules service = new();

    // Layer 1 of A has two entities with modifiers, a camera and a filter. Layer 2 of A has only a filter.
    // B has an empty layer and a layer with one entity.
    private static Scene CreateScene() => Opened(TreeFixtures.CreateScene([2, 2], Fill));

    private static void Fill(Scene scene)
    {
        var layer1 = scene.LayerOfA(0);
        layer1.ModelEntityManager.Edits.AddItem(typeof(Entity));
        layer1.ModelEntityManager.Edits.AddItem(typeof(Entity));
        layer1.CameraManager.Edits.AddItem(typeof(Camera));
        layer1.TextureModifierManager.Edits.AddItem(typeof(Blur));
        var first = (Entity)layer1.ModelEntityManager.ManagerData.Items[0];
        first.ModifierManager.Edits.AddItem(typeof(TranslateModifier));
        first.ModifierManager.Edits.AddItem(typeof(ScaleModifier));
        scene.LayerOfA(1).TextureModifierManager.Edits.AddItem(typeof(Blur));
        ((Layer)scene.B.LayerManager.ManagerData.Items[1]).ModelEntityManager.Edits.AddItem(typeof(Entity));
    }

    private static TreeEntryKey Key(TreeNode node) => TreeKeys.Of(node);

    private TreeLight LightOf(Scene scene, TreeNode source)
    {
        var snapshot = TreeSnapshot.Of(scene.Tree.Roots);
        var entry = snapshot.VisibleEntries().Single(visible => ReferenceEquals(visible.Node, source));
        var candidates = new TreeCandidates(new TreeSlots(service), service, TreeSizes.Default).Of(snapshot, entry);
        return TreeBrightEntries.Of(TreeLiveEntries.Of(snapshot), entry, candidates);
    }

    [Fact]
    public void Of_AnEntity_KeepsEveryLayerWithEntitiesAndEveryEntityBright()
    {
        var scene = CreateScene();

        var light = LightOf(scene, Entity(scene, 0));

        Assert.Contains(Key(scene.LayerNodeOfA(0)), light.PossibleTargets);
        Assert.Contains(Key(scene.LayerNodeOfB(1)), light.PossibleTargets);
        Assert.True(light.IsBright(Key(Entity(scene, 1))));
        Assert.True(light.IsBright(Key(EntityOfB(scene))));
    }

    [Fact]
    public void Of_AnEntity_KeepsEveryOpenLayerBrightAndDimsTheRowsOfItsOtherLists()
    {
        var scene = CreateScene();

        var light = LightOf(scene, Entity(scene, 0));

        Assert.True(light.IsBright(Key(scene.LayerNodeOfA(0))));
        Assert.True(light.IsBright(Key(scene.LayerNodeOfB(1))));
        Assert.False(light.IsBright(Key(scene.Rows<CamerasGroup>(0)[0])));
        Assert.False(light.IsBright(Key(scene.Rows<FiltersGroup>(0)[0])));
    }

    [Fact]
    public void Of_AnEntity_KeepsTheCompositionsBrightAndDimsTheModifiersOfAnEntity()
    {
        var scene = CreateScene();
        var modifiers = Scene.Rows<ModifiersGroup>(Entity(scene, 0));

        var light = LightOf(scene, Entity(scene, 1));

        // A composition takes the entity in a new scene.
        Assert.True(light.IsBright(Key(scene.NodeA)));
        Assert.True(light.IsBright(Key(scene.NodeB)));
        Assert.False(light.IsBright(Key(modifiers[0])));
        Assert.False(light.IsBright(Key(modifiers[1])));
    }

    [Fact]
    public void Of_ALayerWithNoEntity_TakesTheLayerAsAPossibleTarget()
    {
        var scene = CreateScene();
        var layerWithAFilter = scene.LayerNodeOfA(1);

        var light = LightOf(scene, Entity(scene, 0));

        Assert.Contains(Key(scene.LayerNodeOfB(0)), light.PossibleTargets);
        Assert.Contains(Key(layerWithAFilter), light.PossibleTargets);
        Assert.True(light.IsBright(Key(layerWithAFilter)));
        Assert.False(light.IsBright(Key(Scene.Rows<FiltersGroup>(layerWithAFilter)[0])));
    }

    [Fact]
    public void Of_NoCandidate_KeepsTheSourceAndItsSiblingsBright()
    {
        var scene = CreateScene();
        var snapshot = TreeSnapshot.Of(scene.Tree.Roots);
        var source = snapshot.VisibleEntries().Single(entry => ReferenceEquals(entry.Node, Entity(scene, 1)));

        var light = TreeBrightEntries.Of(TreeLiveEntries.Of(snapshot), source, []);

        Assert.Equal([Key(scene.LayerNodeOfA(0))], light.PossibleTargets);
        Assert.True(light.IsBright(source.Key));
        Assert.True(light.IsBright(Key(Entity(scene, 0))));
    }

    [Fact]
    public void Of_AComposition_KeepsTheCompositionsAndTheEntitiesThatCanWearItBright()
    {
        var scene = CreateScene();

        var light = LightOf(scene, scene.NodeA);

        Assert.True(light.IsBright(Key(scene.NodeB)));
        Assert.False(light.IsBright(Key(Entity(scene, 0))));
        Assert.True(light.IsBright(Key(EntityOfB(scene))));
    }
}
