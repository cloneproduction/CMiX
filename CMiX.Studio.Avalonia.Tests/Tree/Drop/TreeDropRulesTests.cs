using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Drop;

// The rules for a drag in the project tree: the same type in the same list, a layer to another composition.
public partial class TreeDropRulesTests
{
    private static class SceneOfB
    {
        public static Layer LayerOfB(Scene scene) => (Layer)scene.B.LayerManager.ManagerData.Items[0];
    }

    [Fact]
    public void Drop_ACompositionAfterAnother_ReordersTheCompositions()
    {
        var scene = CreateScene();

        var outcome = scene.Drop(scene.NodeA, scene.NodeB, DropPosition.After);

        Assert.True(outcome.Moved);
        Assert.Equal(new IControl[] { scene.B, scene.A }, scene.Project.CompositionManager.ManagerData.Items);
    }

    [Fact]
    public void Drop_ACompositionBeforeAnother_ReordersTheCompositions()
    {
        var scene = CreateScene();

        scene.Drop(scene.NodeB, scene.NodeA, DropPosition.Before);

        Assert.Equal(new IControl[] { scene.B, scene.A }, scene.Project.CompositionManager.ManagerData.Items);
    }

    [Fact]
    public void Drop_ALayerAfterTheNextLayer_ReordersTheLayers()
    {
        var scene = CreateScene();
        var first = scene.LayerOfA(0);
        var second = scene.LayerOfA(1);

        scene.Drop(scene.LayerNodeOfA(0), scene.LayerNodeOfA(1), DropPosition.After);

        Assert.Equal(new IControl[] { second, first }, scene.A.LayerManager.ManagerData.Items);
    }

    [Fact]
    public void Drop_AnItemWhereItAlreadyIs_DoesNothing()
    {
        var scene = CreateScene();

        Assert.False(scene.Drop(scene.LayerNodeOfA(0), scene.LayerNodeOfA(1), DropPosition.Before).Moved);
        Assert.False(scene.Drop(scene.LayerNodeOfA(1), scene.LayerNodeOfA(0), DropPosition.After).Moved);
    }

    [Fact]
    public void CanDrop_WhereTheItemAlreadyIs_IsFalse()
    {
        var scene = CreateScene();

        // The first layer before the second layer, or after itself, or before itself: the same place.
        Assert.False(scene.DropRules.CanDrop(scene.LayerNodeOfA(0), scene.LayerNodeOfA(1), DropPosition.Before));
        Assert.False(scene.DropRules.CanDrop(scene.LayerNodeOfA(1), scene.LayerNodeOfA(0), DropPosition.After));
        Assert.False(scene.DropRules.CanDrop(scene.LayerNodeOfA(0), scene.LayerNodeOfA(0), DropPosition.Before));
        Assert.False(scene.DropRules.CanDrop(scene.LayerNodeOfA(0), scene.LayerNodeOfA(0), DropPosition.After));
    }

    [Fact]
    public void CanDrop_ToAnotherPlace_IsTrue()
    {
        var scene = CreateScene();

        Assert.True(scene.DropRules.CanDrop(scene.LayerNodeOfA(0), scene.LayerNodeOfA(1), DropPosition.After));
        Assert.True(scene.DropRules.CanDrop(scene.LayerNodeOfA(1), scene.LayerNodeOfA(0), DropPosition.Before));
    }

    [Fact]
    public void CanDrop_ALayerInsideItsOwnComposition_IsTrueOnlyWhileItIsNotTheLastLayer()
    {
        var scene = CreateScene();

        Assert.True(scene.DropRules.CanDrop(scene.LayerNodeOfA(0), scene.NodeA, DropPosition.Inside));
        Assert.False(scene.DropRules.CanDrop(scene.LayerNodeOfA(1), scene.NodeA, DropPosition.Inside));
    }

    [Fact]
    public void CanDrop_ALayerToAnotherComposition_IsTrueEvenAtTheSameIndex()
    {
        var scene = CreateScene();

        Assert.True(scene.DropRules.CanDrop(scene.LayerNodeOfA(0), scene.NodeB, DropPosition.Inside));
        Assert.True(scene.DropRules.CanDrop(scene.LayerNodeOfA(0), scene.LayerNodeOfB(0), DropPosition.Before));
    }

    [Fact]
    public void Drop_AnEntityBeforeAnotherEntity_ReordersTheList()
    {
        var scene = CreateScene();
        var layer = scene.LayerOfA(0);
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var first = layer.ModelEntityManager.ManagerData.Items[0];
        var second = layer.ModelEntityManager.ManagerData.Items[1];
        var entities = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0));

        scene.Drop(entities[1], entities[0], DropPosition.Before);

        Assert.Equal(new IControl[] { second, first }, layer.ModelEntityManager.ManagerData.Items);
    }

    [Fact]
    public void Drop_ALayerBeforeALayerOfAnotherComposition_MovesTheLayerThere()
    {
        var scene = CreateScene();
        var moved = scene.LayerOfA(0);

        var outcome = scene.Drop(scene.LayerNodeOfA(0), scene.LayerNodeOfB(0), DropPosition.Before);

        Assert.True(outcome.Moved);
        Assert.Single(scene.A.LayerManager.ManagerData.Items);
        Assert.Same(moved, scene.B.LayerManager.ManagerData.Items[0]);
    }

    [Fact]
    public void Drop_ALayerInsideAComposition_MovesTheLayerToTheEnd()
    {
        var scene = CreateScene();
        var moved = scene.LayerOfA(0);

        scene.Drop(scene.LayerNodeOfA(0), scene.NodeB, DropPosition.Inside);

        Assert.Equal(2, scene.B.LayerManager.ManagerData.Items.Count);
        Assert.Same(moved, scene.B.LayerManager.ManagerData.Items[1]);
    }

    [Fact]
    public void Drop_ALayerInsideItsOwnComposition_MovesTheLayerToTheEnd()
    {
        var scene = CreateScene();
        var first = scene.LayerOfA(0);

        scene.Drop(scene.LayerNodeOfA(0), scene.NodeA, DropPosition.Inside);

        Assert.Same(first, scene.A.LayerManager.ManagerData.Items[1]);
    }

    [Fact]
    public void Drop_ALayerWithASharedEntity_StaysAndReturnsTheBlockingItems()
    {
        var scene = CreateScene();
        var moved = scene.LayerOfA(0);
        moved.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (IPrefab)moved.ModelEntityManager.ManagerData.Items[0];
        scene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem(entity);

        var outcome = scene.Drop(scene.LayerNodeOfA(0), scene.NodeB, DropPosition.Inside);

        Assert.False(outcome.Moved);
        Assert.Same(entity, Assert.Single(outcome.Blocking));
        Assert.Equal(2, scene.A.LayerManager.ManagerData.Items.Count);
        Assert.Single(scene.B.LayerManager.ManagerData.Items);
    }

    [Fact]
    public void CanDrop_ALayerWithASharedEntity_IsTrueSoTheUserCanReadTheReason()
    {
        var scene = CreateScene();
        var moved = scene.LayerOfA(0);
        moved.ModelEntityManager.Edits.AddItem(typeof(Entity));
        scene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem((IPrefab)moved.ModelEntityManager.ManagerData.Items[0]);

        Assert.True(scene.DropRules.CanDrop(scene.LayerNodeOfA(0), scene.NodeB, DropPosition.Inside));
    }

    [AvaloniaFact]
    public void DescribeBlock_ALayerWithSharedItems_NamesTheLayerTheCompositionsAndTheItems()
    {
        var scene = CreateScene();
        var moved = scene.LayerOfA(0);
        moved.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (IPrefab)moved.ModelEntityManager.ManagerData.Items[0];
        scene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem(entity);

        var text = scene.DropRules.DescribeBlock(scene.LayerNodeOfA(0), scene.NodeB, DropPosition.Inside, [entity]);

        Assert.Contains($"\"{scene.LayerNodeOfA(0).Header}\"", text);
        Assert.Contains($"\"{scene.NodeA.Header}\"", text);
        Assert.Contains($"\"{scene.NodeB.Header}\"", text);
        Assert.Contains(entity.Name.Value, text);
        Assert.DoesNotContain((char)0x2013, text);
        Assert.DoesNotContain((char)0x2014, text);
    }


    [Fact]
    public void CanDrop_ACompositionInsideAComposition_IsTrue()
    {
        var scene = CreateScene();

        Assert.True(scene.DropRules.CanDrop(scene.NodeA, scene.NodeB, DropPosition.Inside));
    }

    [Fact]
    public void CanDrop_ALayerInsideALayer_IsFalse()
    {
        var scene = CreateScene();

        Assert.False(scene.DropRules.CanDrop(scene.LayerNodeOfA(0), scene.LayerNodeOfA(1), DropPosition.Inside));
    }

    [Fact]
    public void CanDrop_ACompositionBetweenLayers_IsTrue()
    {
        var scene = CreateScene();

        Assert.True(scene.DropRules.CanDrop(scene.NodeA, scene.LayerNodeOfB(0), DropPosition.Before));
    }

    [Fact]
    public void Drop_AnEntityBeforeAnEntityOfAnotherLayer_MovesItThere()
    {
        var scene = CreateScene();
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        scene.LayerOfA(1).ModelEntityManager.Edits.AddItem(typeof(Entity));
        var moved = scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
        var staying = scene.LayerOfA(1).ModelEntityManager.ManagerData.Items[0];
        var source = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0];
        var target = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(1))[0];

        Assert.True(scene.DropRules.CanDrop(source, target, DropPosition.Before));
        var outcome = scene.Drop(source, target, DropPosition.Before);

        Assert.True(outcome.Moved);
        Assert.Empty(scene.LayerOfA(0).ModelEntityManager.ManagerData.Items);
        Assert.Equal(new IControl[] { moved, staying }, scene.LayerOfA(1).ModelEntityManager.ManagerData.Items);
    }

    [Fact]
    public void Drop_AnEntityInsideAnotherLayer_MovesItToTheEndOfItsEntities()
    {
        var scene = CreateScene();
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        scene.LayerOfA(1).ModelEntityManager.Edits.AddItem(typeof(Entity));
        var moved = scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
        var staying = scene.LayerOfA(1).ModelEntityManager.ManagerData.Items[0];
        var source = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0];
        var target = scene.LayerNodeOfA(1);

        Assert.True(scene.DropRules.CanDrop(source, target, DropPosition.Inside));
        scene.Drop(source, target, DropPosition.Inside);

        Assert.Equal(new IControl[] { staying, moved }, scene.LayerOfA(1).ModelEntityManager.ManagerData.Items);
    }

    [Fact]
    public void Drop_AnEntityInsideALayerWithNoEntity_MovesIt()
    {
        var scene = CreateScene();
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        var moved = scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];

        scene.Drop(Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0], scene.LayerNodeOfA(1), DropPosition.Inside);

        Assert.Same(moved, Assert.Single(scene.LayerOfA(1).ModelEntityManager.ManagerData.Items));
    }

    [Fact]
    public void CanDrop_AnEntityIntoACameraOrItsOwnLayer_IsFalse()
    {
        var scene = CreateScene();
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        scene.LayerOfA(1).CameraManager.Edits.AddItem(typeof(Camera));
        var source = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0];

        Assert.False(scene.DropRules.CanDrop(source, Scene.Rows<CamerasGroup>(scene.LayerNodeOfA(1))[0], DropPosition.Inside));
        Assert.False(scene.DropRules.CanDrop(source, scene.LayerNodeOfA(0), DropPosition.Inside));
    }

    [Fact]
    public void CanDrop_ACameraIntoAnotherLayer_IsTrue()
    {
        var scene = CreateScene();
        scene.LayerOfA(0).CameraManager.Edits.AddItem(typeof(Camera));
        var source = Scene.Rows<CamerasGroup>(scene.LayerNodeOfA(0))[0];

        Assert.True(scene.DropRules.CanDrop(source, scene.LayerNodeOfA(1), DropPosition.Inside));
    }

    [Fact]
    public void CanDrop_AnEntityThatTheOtherLayerHasAlready_IsFalse()
    {
        var scene = CreateScene();
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (IPrefab)scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
        scene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem(entity);
        var source = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0];

        Assert.False(scene.DropRules.CanDrop(source, scene.LayerNodeOfA(1), DropPosition.Inside));
    }

    [Fact]
    public void Drop_AnEntityToAnotherComposition_MovesIt()
    {
        var scene = CreateScene();
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
        var source = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0];

        var outcome = scene.Drop(source, scene.LayerNodeOfB(0), DropPosition.Inside);

        Assert.True(outcome.Moved);
        Assert.Empty(scene.LayerOfA(0).ModelEntityManager.ManagerData.Items);
        Assert.Contains(entity, SceneOfB.LayerOfB(scene).ModelEntityManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Drop_AnEntityThatAnotherLayerUsesToAnotherComposition_StaysAndReturnsTheSharingLayers()
    {
        var scene = CreateScene();
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (IPrefab)scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
        scene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem(entity);
        var source = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0];
        var target = scene.LayerNodeOfB(0);

        Assert.True(scene.DropRules.CanDrop(source, target, DropPosition.Inside));
        var outcome = scene.Drop(source, target, DropPosition.Inside);

        Assert.False(outcome.Moved);
        Assert.Same(scene.LayerOfA(1), Assert.Single(outcome.Blocking));
        Assert.Contains(entity, scene.LayerOfA(0).ModelEntityManager.ManagerData.Items);
        Assert.Empty(SceneOfB.LayerOfB(scene).ModelEntityManager.ManagerData.Items);
        var text = scene.DropRules.DescribeBlock(source, target, DropPosition.Inside, outcome.Blocking);
        Assert.Contains("also used by other scenes", text);
        Assert.Contains($"\"{scene.LayerOfA(1).Name.Value}\"", text);
    }

    [AvaloniaFact]
    public void Drop_AnEntityThatTwoOtherLayersUseToAnotherComposition_ReturnsBothLayers()
    {
        var scene = CreateScene();
        scene.A.LayerManager.Edits.AddItem(typeof(Layer));
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (IPrefab)scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
        scene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem(entity);
        scene.LayerOfA(2).ModelEntityManager.Edits.AddExistingItem(entity);
        var source = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0];
        var target = scene.LayerNodeOfB(0);

        var outcome = scene.Drop(source, target, DropPosition.Inside);

        Assert.False(outcome.Moved);
        Assert.Equal([scene.LayerOfA(1), scene.LayerOfA(2)], outcome.Blocking);
        var text = scene.DropRules.DescribeBlock(source, target, DropPosition.Inside, outcome.Blocking);
        Assert.Contains($"\"{scene.LayerOfA(1).Name.Value}\", \"{scene.LayerOfA(2).Name.Value}\"", text);
    }

    [Fact]
    public void Drop_AnEntityThatAnotherLayerUsesToAnotherLayerOfTheSameComposition_Moves()
    {
        var scene = CreateScene();
        scene.A.LayerManager.Edits.AddItem(typeof(Layer));
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (IPrefab)scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
        scene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem(entity);
        var source = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0];

        var outcome = scene.Drop(source, scene.LayerNodeOfA(2), DropPosition.Inside);

        Assert.True(outcome.Moved);
        Assert.Contains(entity, scene.LayerOfA(2).ModelEntityManager.ManagerData.Items);
        Assert.Contains(entity, scene.LayerOfA(1).ModelEntityManager.ManagerData.Items);
        Assert.DoesNotContain(entity, scene.LayerOfA(0).ModelEntityManager.ManagerData.Items);
    }

    [Fact]
    public void CanDrop_ACameraBeforeAnEntity_IsFalse()
    {
        var scene = CreateScene();
        var layer = scene.LayerOfA(0);
        layer.CameraManager.Edits.AddItem(typeof(Camera));
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var camera = Scene.Rows<CamerasGroup>(scene.LayerNodeOfA(0))[0];
        var entity = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0];

        Assert.False(scene.DropRules.CanDrop(camera, entity, DropPosition.Before));
    }

    // The first layer of A has two filters and two entities.
    private static Scene WithFiltersAndEntities() => CreateScene(fill: s =>
    {
        s.Layer.TextureModifierManager.Edits.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));
        s.Layer.TextureModifierManager.Edits.AddItem(typeof(CMiX.Core.Texturing.Filters.Blur));
        s.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        s.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
    });

    [Theory]
    [InlineData(0, DropPosition.Before)]
    [InlineData(0, DropPosition.After)]
    [InlineData(1, DropPosition.Before)]
    [InlineData(1, DropPosition.After)]
    public void CanDrop_AnEntityNextToAFilterOfItsScene_IsFalse(int filterIndex, DropPosition position)
    {
        var scene = WithFiltersAndEntities();
        var entity = scene.Rows<EntitiesGroup>(0)[1];
        var filter = scene.Rows<FiltersGroup>(0)[filterIndex];

        Assert.False(scene.DropRules.CanDrop(entity, filter, position));
        Assert.Null(TreeDropRules.PlaceAt(entity, filter, position));
    }

    [Theory]
    [InlineData(DropPosition.Before)]
    [InlineData(DropPosition.After)]
    public void CanDrop_AFilterNextToAnEntityOfItsScene_IsFalse(DropPosition position)
    {
        var scene = WithFiltersAndEntities();
        var filter = scene.Rows<FiltersGroup>(0)[0];
        var entity = scene.Rows<EntitiesGroup>(0)[0];

        Assert.False(scene.DropRules.CanDrop(filter, entity, position));
        Assert.Null(TreeDropRules.PlaceAt(filter, entity, position));
    }

    [Fact]
    public void Drop_AnEntityBeforeTheFirstEntityOfItsSceneTwice_KeepsTheEntitiesBelowTheFilters()
    {
        var scene = WithFiltersAndEntities();
        var layer = scene.Layer;
        var filters = layer.TextureModifierManager.ManagerData.Items.ToArray();

        for (var i = 0; i < 2; i++)
        {
            var rows = scene.Rows<EntitiesGroup>(0);
            var moved = rows[1].Item!;
            var stays = rows[0].Item!;

            var outcome = scene.Drop(rows[1], rows[0], DropPosition.Before);

            Assert.True(outcome.Moved);
            Assert.Equal([filters[0], filters[1], moved, stays], scene.LayerNode.Children.Select(child => child.Item!));
        }
    }

    [Fact]
    public void Drop_ALayerThatTheTargetRefuses_ReportsNothingHappened()
    {
        var scene = CreateScene();
        var moved = scene.LayerOfA(0);
        scene.B.LayerManager.CanAddExistingItem = _ => false;

        var outcome = scene.Drop(scene.LayerNodeOfA(0), scene.LayerNodeOfB(0), DropPosition.After);

        Assert.Equal(DropOutcome.None, outcome);
        Assert.Contains(moved, scene.A.LayerManager.ManagerData.Items);
        Assert.DoesNotContain(moved, scene.B.LayerManager.ManagerData.Items);
    }

    [Fact]
    public void Drop_ALayerSharedWithAnotherLayer_ReportsTheBlockingItems()
    {
        var scene = CreateScene();
        var moved = scene.LayerOfA(0);
        moved.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (IPrefab)moved.ModelEntityManager.ManagerData.Items[0];
        scene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem(entity);

        var outcome = scene.Drop(scene.LayerNodeOfA(0), scene.LayerNodeOfB(0), DropPosition.After);

        Assert.False(outcome.Moved);
        Assert.Same(entity, Assert.Single(outcome.Blocking));
    }

    [Fact]
    public void Accepts_AnOwnerThatCannotHoldTheType_IsFalse()
    {
        var scene = CreateScene();
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        scene.LayerOfA(1).ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (Entity)scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
        entity.ModifierManager.Edits.AddItem(typeof(TranslateModifier));
        var modifier = Scene.Rows<ModifiersGroup>(Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0])[0];
        var otherEntity = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(1))[0];

        Assert.False(ListRules.CanHold(typeof(Layer), typeof(TranslateModifier)));
        Assert.False(scene.DropRules.CanDrop(modifier, scene.LayerNodeOfB(0), DropPosition.Inside));
        Assert.True(scene.DropRules.CanDrop(modifier, otherEntity, DropPosition.Inside));
    }

    [AvaloniaFact]
    public void BlockReason_AnEntityThatAnotherLayerShares_NamesTheLayer()
    {
        var scene = CreateScene();
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (IPrefab)scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
        scene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem(entity);
        var source = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0];
        var expected = $"Scene \"{scene.LayerOfA(1).Name.Value}\" also holds it";

        Assert.Equal(expected, scene.DropRules.BlockReason(source, scene.LayerNodeOfB(0)));
    }

    [AvaloniaFact]
    public void BlockReason_AModifierForAnOwnerThatCannotHoldIt_GivesTheReason()
    {
        var scene = CreateScene();
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (Entity)scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
        entity.ModifierManager.Edits.AddItem(typeof(TranslateModifier));
        var modifier = Scene.Rows<ModifiersGroup>(Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0])[0];

        Assert.Equal("Cannot put Translate modifier in Scene", scene.DropRules.BlockReason(modifier, scene.LayerNodeOfB(0)));
        Assert.False(scene.DropRules.IsInsideTarget(modifier, scene.LayerNodeOfB(0)));
    }

    [AvaloniaFact]
    public void BlockReason_ATargetListThatRefusesTheItem_NamesTheList()
    {
        var scene = CreateScene();
        scene.B.LayerManager.CanAddExistingItem = _ => false;

        Assert.Equal($"\"{scene.NodeB.Header}\" cannot take \"{scene.LayerNodeOfA(0).Header}\"", scene.DropRules.BlockReason(scene.LayerNodeOfA(0), scene.NodeB));
    }

    // B holds an entity that wears A.
    private static Scene CreateSceneWithAnEntityThatWearsA() => CreateScene(fill: scene =>
    {
        SceneOfB.LayerOfB(scene).ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (Entity)SceneOfB.LayerOfB(scene).ModelEntityManager.ManagerData.Items[0];
        entity.Texture.DiffuseTexture.TextureManager.Edits.AddExistingItem(scene.A);
    });

    [AvaloniaFact]
    public void Drop_AnEntityOnASceneOfAGroupThatItWears_IsRefusedWithTheReason()
    {
        var scene = CreateSceneWithAnEntityThatWearsA();
        var entity = SceneOfB.LayerOfB(scene).ModelEntityManager.ManagerData.Items[0];
        var source = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfB(0))[0];
        var expected = $"\"{scene.LayerOfA(0).Name.Value}\" cannot take \"{source.Header}\"";

        Assert.Equal(expected, scene.DropRules.BlockReason(source, scene.LayerNodeOfA(0)));
        Assert.False(scene.Drop(source, scene.LayerNodeOfA(0), DropPosition.Inside).Moved);
        Assert.Equal(expected, scene.DropRules.BlockReason(source, scene.LayerNodeOfA(0)));
        Assert.False(scene.Drop(source, scene.LayerNodeOfA(0), DropPosition.Inside).Moved);

        Assert.DoesNotContain(entity, scene.LayerOfA(0).ModelEntityManager.ManagerData.Items);
        Assert.Contains(entity, SceneOfB.LayerOfB(scene).ModelEntityManager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Drop_AnEntityInANewSceneOfAGroupThatItWears_IsRefusedWithTheReason()
    {
        var scene = CreateSceneWithAnEntityThatWearsA();
        var entity = SceneOfB.LayerOfB(scene).ModelEntityManager.ManagerData.Items[0];
        var source = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfB(0))[0];
        var expected = $"\"{scene.A.Name.Value}\" cannot take \"{source.Header}\"";

        Assert.Equal(expected, scene.DropRules.BlockReason(source, scene.NodeA));
        Assert.False(scene.Drop(source, scene.NodeA, DropPosition.Inside).Moved);
        Assert.Equal(expected, scene.DropRules.BlockReason(source, scene.NodeA));
        Assert.False(scene.Drop(source, scene.NodeA, DropPosition.Inside).Moved);

        Assert.Equal(2, scene.A.LayerManager.ManagerData.Items.Count);
        Assert.Contains(entity, SceneOfB.LayerOfB(scene).ModelEntityManager.ManagerData.Items);
    }

    [Fact]
    public void BlockReason_AnAllowedDrop_IsNull()
    {
        var scene = CreateScene();
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        var source = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0];

        Assert.Null(scene.DropRules.BlockReason(source, scene.LayerNodeOfB(0)));
        Assert.Null(scene.DropRules.BlockReason(source, scene.LayerNodeOfA(0)));
        Assert.Null(scene.DropRules.BlockReason(scene.LayerNodeOfA(0), scene.NodeB));
    }

    [Fact]
    public void Drop_AnEntityOnALayerEntry_GoesToItsEntities()
    {
        var scene = CreateScene();
        scene.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
        var source = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0];
        var layerEntry = scene.LayerNodeOfB(0);

        Assert.Same(SceneOfB.LayerOfB(scene).ModelEntityManager, TreeDropRules.ListInside(source, layerEntry)!.Manager);
        Assert.True(scene.DropRules.IsInsideTarget(source, layerEntry));

        var outcome = scene.Drop(source, layerEntry, DropPosition.Inside);

        Assert.True(outcome.Moved);
        Assert.Same(entity, Assert.Single(SceneOfB.LayerOfB(scene).ModelEntityManager.ManagerData.Items));
        Assert.Empty(scene.LayerOfA(0).ModelEntityManager.ManagerData.Items);
    }

    [Fact]
    public void CanDrop_ANodeOntoItselfOrItsOwnChild_IsFalse()
    {
        var scene = CreateScene();

        Assert.False(scene.DropRules.CanDrop(scene.NodeA, scene.NodeA, DropPosition.Before));
        Assert.False(scene.DropRules.CanDrop(scene.NodeA, scene.LayerNodeOfA(0), DropPosition.Before));
    }

    [Fact]
    public void PlaceOf_ALayerAfterTheNextLayer_GivesTheListAndTheIndexBeforeTheMove()
    {
        var scene = CreateScene();

        var place = scene.DropRules.PlaceOf(scene.LayerNodeOfA(0), scene.LayerNodeOfA(1), DropPosition.After);

        Assert.Equal(new ListPlace(scene.A.LayerManager, 2), place);
        Assert.Null(scene.DropRules.PlaceOf(scene.LayerNodeOfA(0), scene.LayerNodeOfA(1), DropPosition.Before));
    }

    [Fact]
    public void Drop_ARowWhoseParentEntryIsNotItsList_MovesInItsList()
    {
        var scene = CreateScene(fill: s => AddEntitiesAndCameras(s.Layer));
        using var entry = EntryOfEntitiesAndCameras(scene);
        var before = EntitiesThenCameras(scene.Layer);

        var outcome = scene.Drop(entry.Children[3], entry.Children[2], DropPosition.Before);

        Assert.True(outcome.Moved);
        Assert.Equal([before[3], before[2]], scene.Layer.CameraManager.ManagerData.Items);
        Assert.Equal([before[0], before[1], before[3], before[2]], entry.Children.Select(child => child.Item));
    }

    [Fact]
    public void DropIndexAt_AfterAnEntry_GivesTheNextIndex()
    {
        var scene = CreateScene();

        Assert.Equal(2, TreeDropRules.DropIndexAt(scene.LayerNodeOfA(1), DropPosition.After));
        Assert.Equal(1, TreeDropRules.DropIndexAt(scene.LayerNodeOfA(1), DropPosition.Before));
    }
}
