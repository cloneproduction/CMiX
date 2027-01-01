// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Prefabs.Managers;

// MoveItemTo moves in one list, MoveItemToManager moves a layer to another composition. An item that another layer shares blocks the move.
public class MoveItemTests
{
    private static (IServiceProvider provider, PrefabManager layers, List<Layer> items) ThreeLayers()
    {
        var provider = TestServiceProviderFactory.Create();
        var compositions = provider.GetRequiredService<PrefabManager>();
        compositions.Edits.AddItem(typeof(Composition));
        var layers = ((Composition)compositions.SelectedItem).LayerManager;
        for (var i = 0; i < 3; i++)
            layers.Edits.AddItem(typeof(Layer));
        return (provider, layers, layers.ManagerData.Items.Cast<Layer>().ToList());
    }

    private static (Layer First, Layer Second, Layer Third) ThreeLayersAsTuple()
    {
        var items = ThreeLayers().items;
        return (items[0], items[1], items[2]);
    }

    private sealed class Scene
    {
        public Composition A { get; init; } = null!;
        public Composition B { get; init; } = null!;
        public UndoManager Undo { get; init; } = null!;
        public IServiceProvider Provider { get; init; } = null!;

        public Layer LayerOfA(int index) => (Layer)A.LayerManager.ManagerData.Items[index];
        public Layer LayerOfB(int index) => (Layer)B.LayerManager.ManagerData.Items[index];
    }

    // Composition A holds two layers, composition B holds one.
    private static Scene CreateScene()
    {
        var provider = TestServiceProviderFactory.Create();
        var compositions = provider.GetRequiredService<PrefabManager>();
        compositions.Edits.AddItem(typeof(Composition));
        compositions.Edits.AddItem(typeof(Composition));
        var a = (Composition)compositions.ManagerData.Items[0];
        var b = (Composition)compositions.ManagerData.Items[1];

        a.LayerManager.Edits.AddItem(typeof(Layer));
        a.LayerManager.Edits.AddItem(typeof(Layer));
        b.LayerManager.Edits.AddItem(typeof(Layer));

        var undo = provider.GetRequiredService<UndoManager>();
        undo.Clear();
        return new Scene { A = a, B = b, Undo = undo, Provider = provider };
    }

    [Fact]
    public void MoveItemTo_AnotherIndex_MovesTheItemAndUndoPutsItBack()
    {
        var (provider, layers, items) = ThreeLayers();
        var undo = provider.GetRequiredService<UndoManager>();

        layers.Edits.MoveItemTo(items[0], 2);
        Assert.Equal(new[] { items[1], items[2], items[0] }, layers.ManagerData.Items);

        undo.Undo();
        Assert.Equal(items, layers.ManagerData.Items);

        undo.Redo();
        Assert.Equal(new[] { items[1], items[2], items[0] }, layers.ManagerData.Items);
    }

    [Fact]
    public void MoveItemTo_AnotherIndex_SendsOneMoveMessage()
    {
        var (provider, layers, items) = ThreeLayers();
        var sender = new RecordingMessageSender();
        provider.GetRequiredService<ControlMessenger>().Register(sender);

        layers.Edits.MoveItemTo(items[2], 0);

        var message = Assert.Single(sender.Sent.OfType<MessageMoveItem>());
        Assert.Equal(2, message.OldIndex);
        Assert.Equal(0, message.NewIndex);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(3)]
    public void MoveItemTo_WithTheSameOrABadIndex_DoesNothing(int newIndex)
    {
        var (provider, layers, items) = ThreeLayers();
        var sender = new RecordingMessageSender();
        provider.GetRequiredService<ControlMessenger>().Register(sender);

        layers.Edits.MoveItemTo(items[0], newIndex);

        Assert.Equal(items, layers.ManagerData.Items);
        Assert.Empty(sender.Sent.OfType<MessageMoveItem>());
    }

    [Fact]
    public void MoveItemTo_ForAnItemOfAnotherList_DoesNothing()
    {
        var (_, layers, items) = ThreeLayers();
        var other = ThreeLayers().items[0];

        layers.Edits.MoveItemTo(other, 1);

        Assert.Equal(items, layers.ManagerData.Items);
    }

    [Fact]
    public void MoveItemUpAndDown_TheMiddleItem_MoveItOnePlace()
    {
        var (_, layers, items) = ThreeLayers();

        layers.Edits.MoveItemUp(items[1]);
        Assert.Equal(new[] { items[1], items[0], items[2] }, layers.ManagerData.Items);

        layers.Edits.MoveItemDown(items[1]);
        Assert.Equal(items, layers.ManagerData.Items);
    }

    [Fact]
    public void MoveItemToTopAndBottom_TheMiddleItem_MoveItToTheEdges()
    {
        var (_, layers, items) = ThreeLayers();

        layers.Edits.MoveItemToTop(items[1]);
        Assert.Equal(new[] { items[1], items[0], items[2] }, layers.ManagerData.Items);

        layers.Edits.MoveItemToBottom(items[1]);
        Assert.Equal(new[] { items[0], items[2], items[1] }, layers.ManagerData.Items);
    }

    [Fact]
    public void MoveItemToBottom_AnItem_KeepsTheSelectionAndIsOneUndoStep()
    {
        var (provider, layers, items) = ThreeLayers();
        layers.SelectAt(1);

        layers.Edits.MoveItemToBottom(items[0]);
        Assert.Same(items[1], layers.SelectedItem);

        provider.GetRequiredService<UndoManager>().Undo();
        Assert.Equal(items, layers.ManagerData.Items);
    }

    [Fact]
    public void CanMoveItem_AnItemOfAnotherList_IsFalse()
    {
        var (_, layers, _) = ThreeLayers();
        var other = ThreeLayers().items[0];

        Assert.False(layers.CanMoveItemUp(other));
        Assert.False(layers.CanMoveItemDown(other));
    }

    [Fact]
    public void CanMoveItemUp_TheFirstItem_IsFalse()
    {
        var (_, layers, items) = ThreeLayers();

        Assert.False(layers.CanMoveItemUp(items[0]));
        Assert.True(layers.CanMoveItemUp(items[1]));
    }

    [Fact]
    public void CanMoveItemDown_TheLastItem_IsFalse()
    {
        var (_, layers, items) = ThreeLayers();

        Assert.False(layers.CanMoveItemDown(items[2]));
        Assert.True(layers.CanMoveItemDown(items[1]));
    }

    [Fact]
    public void MoveItemToManager_ALayer_LeavesTheSourceAndEntersTheTargetAtTheIndex()
    {
        var scene = CreateScene();
        var moved = scene.LayerOfA(0);
        var stays = scene.LayerOfA(1);
        var other = scene.LayerOfB(0);

        var result = scene.B.LayerManager.Edits.MoveItemToManager(moved, scene.A.LayerManager, 0);

        Assert.True(result.Moved);
        Assert.Empty(result.Blocking);
        Assert.Equal(new IControl[] { stays }, scene.A.LayerManager.ManagerData.Items);
        Assert.Equal(new IControl[] { moved, other }, scene.B.LayerManager.ManagerData.Items);
    }

    [Fact]
    public void MoveItemToManager_AnIndexPastTheEnd_AppendsTheLayer()
    {
        var scene = CreateScene();
        var moved = scene.LayerOfA(0);
        var other = scene.LayerOfB(0);

        scene.B.LayerManager.Edits.MoveItemToManager(moved, scene.A.LayerManager, 99);

        Assert.Equal(new IControl[] { other, moved }, scene.B.LayerManager.ManagerData.Items);
    }

    [Fact]
    public void MoveItemToManager_ALayer_KeepsItsItems()
    {
        var scene = CreateScene();
        var repository = scene.Provider.GetRequiredService<ControlRepository>();
        var moved = scene.LayerOfA(0);
        moved.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = moved.ModelEntityManager.ManagerData.Items[0];

        scene.B.LayerManager.Edits.MoveItemToManager(moved, scene.A.LayerManager, 0);

        Assert.Same(moved, repository.GetControl(moved.ID));
        Assert.Same(entity, repository.GetControl(entity.ID));
        Assert.Same(entity, Assert.Single(moved.ModelEntityManager.ManagerData.Items));
    }

    [Fact]
    public void MoveItemToManager_ALayer_IsOneUndoStep()
    {
        var scene = CreateScene();
        var moved = scene.LayerOfA(0);
        var stays = scene.LayerOfA(1);
        var other = scene.LayerOfB(0);

        scene.B.LayerManager.Edits.MoveItemToManager(moved, scene.A.LayerManager, 0);
        scene.Undo.Undo();

        Assert.Equal(new IControl[] { moved, stays }, scene.A.LayerManager.ManagerData.Items);
        Assert.Equal(new IControl[] { other }, scene.B.LayerManager.ManagerData.Items);
    }

    [Fact]
    public void MoveItemToManager_ALayer_SendsOneMessage()
    {
        var scene = CreateScene();
        var sender = new RecordingMessageSender();
        scene.Provider.GetRequiredService<ControlMessenger>().Register(sender);

        scene.B.LayerManager.Edits.MoveItemToManager(scene.LayerOfA(0), scene.A.LayerManager, 0);

        Assert.IsType<MessageTransaction>(Assert.Single(sender.Outgoing));
        Assert.Single(sender.Sent.OfType<MessageAddItem>());
        Assert.Single(sender.Sent.OfType<MessageRemoveItem>());
    }

    [Fact]
    public void MoveItemToManager_AnEntitySharedWithAnotherLayerOfTheSource_ChangesNothing()
    {
        var scene = CreateScene();
        var moved = scene.LayerOfA(0);
        var stays = scene.LayerOfA(1);
        moved.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (IPrefab)moved.ModelEntityManager.ManagerData.Items[0];
        stays.ModelEntityManager.Edits.AddExistingItem(entity);
        scene.Undo.Clear();

        var result = scene.B.LayerManager.Edits.MoveItemToManager(moved, scene.A.LayerManager, 0);

        Assert.False(result.Moved);
        Assert.Same(entity, Assert.Single(result.Blocking));
        Assert.Equal(2, scene.A.LayerManager.ManagerData.Items.Count);
        Assert.Single(scene.B.LayerManager.ManagerData.Items);
        Assert.False(scene.Undo.CanUndo);
    }

    [Fact]
    public void MoveItemToManager_AnEntitySharedWithALayerOfTheTarget_IsAllowed()
    {
        var scene = CreateScene();
        var moved = scene.LayerOfA(0);
        moved.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (IPrefab)moved.ModelEntityManager.ManagerData.Items[0];
        scene.LayerOfB(0).ModelEntityManager.Edits.AddExistingItem(entity);

        var result = scene.B.LayerManager.Edits.MoveItemToManager(moved, scene.A.LayerManager, 0);

        Assert.True(result.Moved);
        Assert.Contains(moved, scene.B.LayerManager.ManagerData.Items);
    }

    [Fact]
    public void MoveItemToManager_TheSameList_DoesNothing()
    {
        var scene = CreateScene();
        var moved = scene.LayerOfA(0);

        var result = scene.A.LayerManager.Edits.MoveItemToManager(moved, scene.A.LayerManager, 1);

        Assert.Same(MoveResult.None, result);
        Assert.Equal(2, scene.A.LayerManager.ManagerData.Items.Count);
        Assert.False(scene.Undo.CanUndo);
    }

    [Fact]
    public void MoveItemToManager_AnItemThatIsNotInTheSource_DoesNothing()
    {
        var scene = CreateScene();
        var notInA = scene.LayerOfB(0);

        scene.B.LayerManager.Edits.MoveItemToManager(notInA, scene.A.LayerManager, 0);

        Assert.Single(scene.B.LayerManager.ManagerData.Items);
        Assert.Equal(2, scene.A.LayerManager.ManagerData.Items.Count);
        Assert.False(scene.Undo.CanUndo);
    }

    [Fact]
    public void MoveItemToManager_ASourceWithoutTheItem_ReportsNothingHappened()
    {
        var scene = CreateScene();
        var notInA = scene.LayerOfB(0);

        var result = scene.B.LayerManager.Edits.MoveItemToManager(notInA, scene.A.LayerManager, 0);

        Assert.Same(MoveResult.None, result);
        Assert.False(result.Moved);
        Assert.Empty(result.Blocking);
    }

    [Fact]
    public void MoveItemToManager_ARefusedItem_IsNotMovedAndWritesNoUndoStep()
    {
        var scene = CreateScene();
        var moved = scene.LayerOfA(0);
        scene.B.LayerManager.CanAddExistingItem = control => !ReferenceEquals(control, moved);

        var result = scene.B.LayerManager.Edits.MoveItemToManager(moved, scene.A.LayerManager, 0);

        Assert.Same(MoveResult.None, result);
        Assert.Equal(2, scene.A.LayerManager.ManagerData.Items.Count);
        Assert.DoesNotContain(moved, scene.B.LayerManager.ManagerData.Items);
        Assert.False(scene.Undo.CanUndo);
    }

    [Fact]
    public void Receive_AnAddThenARemoveOfTheSameLayer_MovesTheSameInstance()
    {
        var sender = TestServiceProviderFactory.Create();
        var senderA = sender.GetRequiredService<PrefabManager>();
        var senderB = sender.GetRequiredService<PrefabManager>();
        senderA.Edits.AddItem(typeof(Layer));
        var layer = (Layer)senderA.SelectedItem;
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));

        var receiver = TestServiceProviderFactory.Create();
        var repository = receiver.GetRequiredService<ControlRepository>();
        var a = receiver.GetRequiredService<PrefabManager>();
        var b = receiver.GetRequiredService<PrefabManager>();
        a.ManagerData.ID = senderA.ManagerData.ID;
        b.ManagerData.ID = senderB.ManagerData.ID;
        a.Receive(new MessageAddItem(senderA.ManagerData.ID, layer.ToModel(), 0));
        var received = a.ManagerData.Items[0];

        // The sender adds the layer to the target first, then removes it from the source.
        b.Receive(new MessageAddItem(senderB.ManagerData.ID, layer.ToModel(), 0));
        a.Receive(new MessageRemoveItem(senderA.ManagerData.ID, layer.ID, -1));

        Assert.Empty(a.ManagerData.Items);
        Assert.Same(received, Assert.Single(b.ManagerData.Items));
        Assert.Same(received, repository.GetControl(layer.ID));
        Assert.Single(repository.Entities);
    }

    [Fact]
    public void GetSharedItems_NothingIsShared_IsEmpty()
    {
        var (first, second, _) = ThreeLayersAsTuple();
        first.ModelEntityManager.Edits.AddItem(typeof(Entity));
        second.ModelEntityManager.Edits.AddItem(typeof(Entity));

        Assert.Empty(first.GetSharedItems([first, second]));
    }

    [Fact]
    public void GetSharedItems_AnEntityHeldByAnotherLayer_IsListed()
    {
        var (first, second, _) = ThreeLayersAsTuple();
        first.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (IPrefab)first.ModelEntityManager.SelectedItem;
        second.ModelEntityManager.Edits.AddExistingItem(entity);

        var shared = first.GetSharedItems([first, second]);

        Assert.Same(entity, Assert.Single(shared));
    }

    [Fact]
    public void GetSharedItems_ACameraAndALightHeldByAnotherLayer_AreListed()
    {
        var (first, second, _) = ThreeLayersAsTuple();
        first.CameraManager.Edits.AddItem(typeof(Camera));
        first.LightManager.Edits.AddItem(typeof(LightEntity));
        var camera = (IPrefab)first.CameraManager.SelectedItem;
        var light = (IPrefab)first.LightManager.SelectedItem;
        second.CameraManager.Edits.AddExistingItem(camera);
        second.LightManager.Edits.AddExistingItem(light);

        var shared = first.GetSharedItems([second]);

        Assert.Equal([camera, light], shared);
    }

    [Fact]
    public void GetSharedItems_ALayerOutsideTheList_IsNotCounted()
    {
        var (first, second, third) = ThreeLayersAsTuple();
        first.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (IPrefab)first.ModelEntityManager.SelectedItem;
        second.ModelEntityManager.Edits.AddExistingItem(entity);

        Assert.Empty(first.GetSharedItems([third]));
    }

    [Fact]
    public void GetSharedItems_TheLayerItselfInTheList_IsIgnored()
    {
        var (first, _, _) = ThreeLayersAsTuple();
        first.ModelEntityManager.Edits.AddItem(typeof(Entity));

        Assert.Empty(first.GetSharedItems([first]));
    }

    [Fact]
    public void GetLayersHolding_AnEntityHeldByTwoOtherLayers_ListsBoth()
    {
        var (first, second, third) = ThreeLayersAsTuple();
        first.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (IPrefab)first.ModelEntityManager.SelectedItem;
        second.ModelEntityManager.Edits.AddExistingItem(entity);
        third.ModelEntityManager.Edits.AddExistingItem(entity);

        var layers = first.GetLayersHolding(entity, [first, second, third]);

        Assert.Equal([second, third], layers);
    }

    [Fact]
    public void GetLayersHolding_TheLayerItselfInTheList_IsIgnored()
    {
        var (first, _, _) = ThreeLayersAsTuple();
        first.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (IPrefab)first.ModelEntityManager.SelectedItem;

        Assert.Empty(first.GetLayersHolding(entity, [first]));
    }

    [Fact]
    public void GetLayersHolding_AnItemNobodyElseHolds_IsEmpty()
    {
        var (first, second, third) = ThreeLayersAsTuple();
        first.ModelEntityManager.Edits.AddItem(typeof(Entity));
        second.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (IPrefab)first.ModelEntityManager.ManagerData.Items[0];

        Assert.Empty(first.GetLayersHolding(entity, [first, second, third]));
    }

    [Fact]
    public void CanMoveItemUp_WithEachItem_IsFalseOnlyForTheFirstItem()
    {
        var (_, layers, items) = ThreeLayers();

        Assert.Equal(new[] { false, true, true }, items.Select(layers.CanMoveItemUp));
    }

    [Fact]
    public void CanMoveItemDown_WithEachItem_IsFalseOnlyForTheLastItem()
    {
        var (_, layers, items) = ThreeLayers();

        Assert.Equal(new[] { true, true, false }, items.Select(layers.CanMoveItemDown));
    }

    [Fact]
    public void CanMoveItemUp_NoItem_IsFalse()
    {
        var (_, layers, _) = ThreeLayers();

        Assert.False(layers.CanMoveItemUp(null));
    }

    [Fact]
    public void CanMoveItemDown_NoItem_IsFalse()
    {
        var (_, layers, _) = ThreeLayers();

        Assert.False(layers.CanMoveItemDown(null));
    }
}
