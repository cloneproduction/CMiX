// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing;
using CMiX.Foundation;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Compositing;

// A worn composable cannot hold its wearer at any depth: the wearer would render itself.
public class ComposableLoopRulesTests
{
    private sealed record Scene(PrefabManager Compositions, Composition Group, Layer Layer, IControl Entity);

    // A group with one layer that holds one item of the kind.
    private static Scene GroupWith(Type kind)
    {
        var compositions = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
        var group = (Composition)AddTo(compositions, typeof(Composition));
        var layer = (Layer)AddTo(group.LayerManager, typeof(Layer));
        return new Scene(compositions, group, layer, AddTo(layer.ModelEntityManager, kind));
    }

    private static IControl AddTo(PrefabManager manager, Type type)
    {
        manager.Edits.AddItem(type);
        return manager.SelectedItem;
    }

    private static PrefabManager WornBy(IControl entity) => ((ITexturable)entity).Texture.DiffuseTexture.TextureManager;

    [Fact]
    public void WouldLoop_TheSceneOfTheEntity_IsTrue()
    {
        var scene = GroupWith(typeof(Entity));

        Assert.True(ComposableLoopRules.WouldLoop(scene.Entity, scene.Layer));
    }

    [Fact]
    public void WouldLoop_AGroupAboveTheEntity_IsTrue()
    {
        var scene = GroupWith(typeof(Entity));
        var inner = (Composition)AddTo(scene.Group.LayerManager, typeof(Composition));
        var innerLayer = (Layer)AddTo(inner.LayerManager, typeof(Layer));
        var entity = AddTo(innerLayer.ModelEntityManager, typeof(Entity));

        Assert.True(ComposableLoopRules.WouldLoop(entity, inner));
        Assert.True(ComposableLoopRules.WouldLoop(entity, scene.Group));
    }

    [Fact]
    public void WouldLoop_AGroupBeside_IsFalse()
    {
        var scene = GroupWith(typeof(Entity));
        var beside = (Composition)AddTo(scene.Compositions, typeof(Composition));
        AddTo(beside.LayerManager, typeof(Layer));

        Assert.False(ComposableLoopRules.WouldLoop(scene.Entity, beside));
    }

    [Fact]
    public void WouldLoop_AGroupWithAnEntityThatWearsTheGroupOfTheEntity_IsTrue()
    {
        var scene = GroupWith(typeof(Entity));
        var other = (Composition)AddTo(scene.Compositions, typeof(Composition));
        var otherLayer = (Layer)AddTo(other.LayerManager, typeof(Layer));
        var otherEntity = AddTo(otherLayer.ModelEntityManager, typeof(Entity));
        WornBy(otherEntity).Edits.AddExistingItem(scene.Group);

        Assert.True(ComposableLoopRules.WouldLoop(scene.Entity, other));
    }

    [Theory]
    [InlineData(typeof(Entity))]
    [InlineData(typeof(FullscreenQuad))]
    public void AddExistingItem_TheGroupOfTheWearer_LeavesItOut(Type kind)
    {
        var scene = GroupWith(kind);

        WornBy(scene.Entity).Edits.AddExistingItem(scene.Group);

        Assert.Empty(WornBy(scene.Entity).ManagerData.Items);
    }

    [Theory]
    [InlineData(typeof(Entity))]
    [InlineData(typeof(FullscreenQuad))]
    public void AddExistingItem_AGroupBeside_TakesIt(Type kind)
    {
        var scene = GroupWith(kind);
        var beside = (Composition)AddTo(scene.Compositions, typeof(Composition));

        WornBy(scene.Entity).Edits.AddExistingItem(beside);

        Assert.Same(beside, Assert.Single(WornBy(scene.Entity).ManagerData.Items));
    }

    [Fact]
    public void MoveItemToManager_AGroupIntoAGroupThatItHolds_IsRefused()
    {
        var scene = GroupWith(typeof(Entity));
        var nested = (Composition)AddTo(scene.Group.LayerManager, typeof(Composition));

        Assert.False(nested.LayerManager.Edits.MoveItemToManager(scene.Group, scene.Compositions, 0).Moved);
        Assert.False(nested.LayerManager.Edits.MoveItemToManager(scene.Group, scene.Compositions, 0).Moved);

        Assert.Contains(scene.Group, scene.Compositions.ManagerData.Items);
        Assert.Empty(nested.LayerManager.ManagerData.Items);
    }

    [Fact]
    public void MoveItemToManager_AnEntityIntoASceneOfAGroupThatItWears_IsRefused()
    {
        var scene = GroupWith(typeof(Entity));
        var other = (Composition)AddTo(scene.Compositions, typeof(Composition));
        var otherLayer = (Layer)AddTo(other.LayerManager, typeof(Layer));
        var entity = AddTo(otherLayer.ModelEntityManager, typeof(Entity));
        WornBy(entity).Edits.AddExistingItem(scene.Group);

        Assert.False(scene.Layer.ModelEntityManager.Edits.MoveItemToManager(entity, otherLayer.ModelEntityManager, 0).Moved);
        Assert.False(scene.Layer.ModelEntityManager.Edits.MoveItemToManager(entity, otherLayer.ModelEntityManager, 0).Moved);

        Assert.DoesNotContain(entity, scene.Layer.ModelEntityManager.ManagerData.Items);
        Assert.Same(entity, Assert.Single(otherLayer.ModelEntityManager.ManagerData.Items));
    }

    [Fact]
    public void MoveItemToManager_AnEntityIntoASceneOfAGroupThatItDoesNotWear_Moves()
    {
        var scene = GroupWith(typeof(Entity));
        var other = (Composition)AddTo(scene.Compositions, typeof(Composition));
        var otherLayer = (Layer)AddTo(other.LayerManager, typeof(Layer));
        var entity = AddTo(otherLayer.ModelEntityManager, typeof(Entity));
        var beside = (Composition)AddTo(scene.Compositions, typeof(Composition));
        WornBy(entity).Edits.AddExistingItem(beside);

        Assert.True(scene.Layer.ModelEntityManager.Edits.MoveItemToManager(entity, otherLayer.ModelEntityManager, 0).Moved);

        Assert.Contains(entity, scene.Layer.ModelEntityManager.ManagerData.Items);
    }

    [Fact]
    public void MoveItemToManager_AGroupIntoAGroupBeside_Moves()
    {
        var scene = GroupWith(typeof(Entity));
        var beside = (Composition)AddTo(scene.Compositions, typeof(Composition));

        Assert.True(beside.LayerManager.Edits.MoveItemToManager(scene.Group, scene.Compositions, 0).Moved);

        Assert.Same(scene.Group, Assert.Single(beside.LayerManager.ManagerData.Items));
    }
}
