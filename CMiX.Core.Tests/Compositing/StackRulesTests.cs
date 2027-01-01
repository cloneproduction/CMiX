// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Compositing;

public class StackRulesTests
{
    private readonly StackRules rules;
    private readonly Project project;
    private readonly UndoManager undo;

    public StackRulesTests()
    {
        var provider = TestServiceProviderFactory.Create();
        rules = provider.GetRequiredService<StackRules>();
        project = provider.GetRequiredService<Project>();
        undo = provider.GetRequiredService<UndoManager>();
        provider.GetRequiredService<ControlRegistry>().ActivateAll();
    }

    private PrefabManager Root => project.CompositionManager;

    private Composition AddGroup(PrefabManager stack, int output)
    {
        stack.Edits.AddItem(typeof(Composition));
        var group = (Composition)stack.ManagerData.Items[^1];
        group.SelectedOutput.Value = output;
        return group;
    }

    [Fact]
    public void AddItemInNewScene_AnEntity_MakesItsSceneInOneUndoStep()
    {
        var group = AddGroup(Root, 1);
        undo.Clear();

        var content = rules.AddItemInNewScene(group.LayerManager, typeof(Entity), 0);

        var scene = Assert.IsType<Layer>(Assert.Single(group.LayerManager.ManagerData.Items));
        Assert.Same(content, Assert.Single(scene.ModelEntityManager.ManagerData.Items));
        Assert.Equal(((Entity)content).Name.Value, scene.Name.Value);
        Assert.Equal(1, undo.StepCount);

        undo.Undo();
        Assert.Empty(group.LayerManager.ManagerData.Items);
    }

    [Fact]
    public void AddItemInNewScene_ACamera_PutsItInTheCameras()
    {
        var content = rules.AddItemInNewScene(Root, typeof(Camera), 0);

        var scene = Assert.IsType<Layer>(Assert.Single(Root.ManagerData.Items));
        Assert.Same(content, Assert.Single(scene.CameraManager.ManagerData.Items));
        Assert.Empty(scene.ModelEntityManager.ManagerData.Items);
    }

    [Fact]
    public void AddItemInNewScene_AtTheRoot_GivesOutputOne()
    {
        rules.AddItemInNewScene(Root, typeof(Entity), 0);

        var scene = Assert.IsType<Layer>(Assert.Single(Root.ManagerData.Items));
        Assert.Equal(1, scene.SelectedOutput.Value);
    }

    [Fact]
    public void AddItemInNewScene_ATypeThatNoSceneHolds_AddsNothing()
    {
        undo.Clear();

        Assert.Null(rules.AddItemInNewScene(Root, typeof(TranslateModifier), 0));
        Assert.Null(rules.AddItemInNewScene(Root, typeof(TranslateModifier), 0));

        Assert.Empty(Root.ManagerData.Items);
        Assert.Equal(0, undo.StepCount);
    }

    private static Layer AddScene(PrefabManager stack)
    {
        stack.Edits.AddItem(typeof(Layer));
        return (Layer)stack.ManagerData.Items[^1];
    }

    [Fact]
    public void MoveItemInNewScene_AnEntity_MakesItsSceneAtTheIndexInOneUndoStep()
    {
        var group = AddGroup(Root, 1);
        var other = AddGroup(Root, 2);
        var from = AddScene(group.LayerManager);
        AddScene(other.LayerManager);
        from.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (Entity)from.ModelEntityManager.ManagerData.Items[0];
        undo.Clear();

        var made = rules.MoveItemInNewScene(entity, from.ModelEntityManager, other.LayerManager, 0);

        var scene = Assert.IsType<Layer>(other.LayerManager.ManagerData.Items[0]);
        Assert.Same(made, scene);
        Assert.Equal(2, other.LayerManager.ManagerData.Items.Count);
        Assert.Same(entity, Assert.Single(scene.ModelEntityManager.ManagerData.Items));
        Assert.Empty(from.ModelEntityManager.ManagerData.Items);
        Assert.Equal(entity.Name.Value, scene.Name.Value);
        Assert.Equal(1, undo.StepCount);

        undo.Undo();
        Assert.Single(other.LayerManager.ManagerData.Items);
        Assert.Same(entity, Assert.Single(from.ModelEntityManager.ManagerData.Items));

        undo.Redo();
        Assert.Equal(2, other.LayerManager.ManagerData.Items.Count);
        Assert.Empty(from.ModelEntityManager.ManagerData.Items);
    }

    [Fact]
    public void MoveItemInNewScene_ACamera_PutsItInTheCameras()
    {
        var group = AddGroup(Root, 1);
        var from = AddScene(group.LayerManager);
        from.CameraManager.Edits.AddItem(typeof(Camera));
        var camera = from.CameraManager.ManagerData.Items[0];

        var scene = (Layer)rules.MoveItemInNewScene(camera, from.CameraManager, group.LayerManager, 1);

        Assert.Same(scene, group.LayerManager.ManagerData.Items[1]);
        Assert.Same(camera, Assert.Single(scene.CameraManager.ManagerData.Items));
        Assert.Empty(from.CameraManager.ManagerData.Items);
    }

    [Fact]
    public void MoveItemInNewScene_ToTheRoot_KeepsTheShownOutput()
    {
        var group = AddGroup(Root, 3);
        var from = AddScene(group.LayerManager);
        from.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = from.ModelEntityManager.ManagerData.Items[0];

        var scene = (Layer)rules.MoveItemInNewScene(entity, from.ModelEntityManager, Root, 1);

        Assert.Equal(new IControl[] { group, scene }, Root.ManagerData.Items);
        Assert.Equal(3, scene.SelectedOutput.Value);
    }

    [Fact]
    public void MoveItemInNewScene_ToTheRootFromOutputZero_GivesOutputOne()
    {
        var group = AddGroup(Root, 0);
        var from = AddScene(group.LayerManager);
        from.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = from.ModelEntityManager.ManagerData.Items[0];

        var scene = (Layer)rules.MoveItemInNewScene(entity, from.ModelEntityManager, Root, 1);

        Assert.Equal(1, scene.SelectedOutput.Value);
    }

    [Fact]
    public void MoveItemInNewScene_AContentThatIsNotInTheSource_ChangesNothing()
    {
        var group = AddGroup(Root, 1);
        var from = AddScene(group.LayerManager);
        var other = AddScene(group.LayerManager);
        from.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = from.ModelEntityManager.ManagerData.Items[0];
        undo.Clear();

        Assert.Null(rules.MoveItemInNewScene(entity, other.ModelEntityManager, Root, 0));
        Assert.Null(rules.MoveItemInNewScene(entity, other.ModelEntityManager, Root, 0));

        Assert.Single(Root.ManagerData.Items);
        Assert.Equal(0, undo.StepCount);
    }

    [Fact]
    public void MoveItemInNewScene_AnEntityIntoAGroupThatItWears_ChangesNothing()
    {
        var group = AddGroup(Root, 1);
        var other = AddGroup(Root, 2);
        AddScene(group.LayerManager);
        var from = AddScene(other.LayerManager);
        from.ModelEntityManager.Edits.AddItem(typeof(Entity));
        var entity = (Entity)from.ModelEntityManager.ManagerData.Items[0];
        entity.Texture.DiffuseTexture.TextureManager.Edits.AddExistingItem(group);
        undo.Clear();

        Assert.Null(rules.MoveItemInNewScene(entity, from.ModelEntityManager, group.LayerManager, 0));
        Assert.Null(rules.MoveItemInNewScene(entity, from.ModelEntityManager, group.LayerManager, 0));

        Assert.Single(group.LayerManager.ManagerData.Items);
        Assert.Same(entity, Assert.Single(from.ModelEntityManager.ManagerData.Items));
        Assert.Equal(0, undo.StepCount);
    }

    [Fact]
    public void GroupItems_TwoItems_KeepsTheirOrder()
    {
        var a = AddGroup(Root, 1);
        var b = AddGroup(Root, 2);
        var c = AddGroup(Root, 3);

        var group = Assert.IsType<Composition>(rules.GroupItems(Root, [c, b], b));

        Assert.Equal(new IControl[] { a, group }, Root.ManagerData.Items);
        Assert.Equal(new IControl[] { b, c }, group.LayerManager.ManagerData.Items);
    }

    [Fact]
    public void GroupItems_AtTheActiveItem_PutsTheGroupAtItsPlace()
    {
        var a = AddGroup(Root, 1);
        var b = AddGroup(Root, 2);
        var c = AddGroup(Root, 3);
        var d = AddGroup(Root, 4);
        undo.Clear();

        for (var i = 0; i < 2; i++)
        {
            var group = Assert.IsType<Composition>(rules.GroupItems(Root, [c, a], c));

            Assert.Equal(new IControl[] { b, group, d }, Root.ManagerData.Items);
            Assert.Equal(new IControl[] { a, c }, group.LayerManager.ManagerData.Items);
            Assert.Equal(1, undo.StepCount);

            undo.Undo();
            Assert.Equal(new IControl[] { a, b, c, d }, Root.ManagerData.Items);
        }
    }

    [Fact]
    public void GroupItems_AnActiveItemThatIsNotOneOfTheItems_ChangesNothing()
    {
        var a = AddGroup(Root, 1);
        var b = AddGroup(Root, 2);
        var c = AddGroup(Root, 3);
        undo.Clear();

        Assert.Null(rules.GroupItems(Root, [a, b], c));
        Assert.Null(rules.GroupItems(Root, [a, b], c));

        Assert.Equal(new IControl[] { a, b, c }, Root.ManagerData.Items);
        Assert.Equal(0, undo.StepCount);
    }

    [Fact]
    public void AddItem_AtTheRoot_GivesOutputOneInOneUndoStep()
    {
        undo.Clear();

        var scene = Assert.IsType<Layer>(rules.AddItem(Root, typeof(Layer), 0));

        Assert.Same(scene, Assert.Single(Root.ManagerData.Items));
        Assert.Equal(1, scene.SelectedOutput.Value);
        Assert.Equal(1, undo.StepCount);
        undo.Undo();
        Assert.Empty(Root.ManagerData.Items);
    }

    [Fact]
    public void AddItem_InAGroup_GivesOutputZero()
    {
        var group = AddGroup(Root, 1);

        var nested = Assert.IsType<Composition>(rules.AddItem(group.LayerManager, typeof(Composition), 0));

        Assert.Same(nested, Assert.Single(group.LayerManager.ManagerData.Items));
        Assert.Equal(0, nested.SelectedOutput.Value);
    }

    [Fact]
    public void AddItem_AtAnIndex_PutsTheItemThere()
    {
        var a = AddGroup(Root, 2);
        var b = AddGroup(Root, 3);
        undo.Clear();

        var scene = Assert.IsType<Layer>(rules.AddItem(Root, typeof(Layer), 1));

        Assert.Equal(new IControl[] { a, scene, b }, Root.ManagerData.Items);
        Assert.Equal(1, scene.SelectedOutput.Value);
        Assert.Equal(1, undo.StepCount);
    }

    [Fact]
    public void AddItemInNewScene_AtAnIndex_PutsTheNewSceneThere()
    {
        var a = AddGroup(Root, 2);
        var b = AddGroup(Root, 3);
        undo.Clear();

        for (var i = 0; i < 2; i++)
        {
            var content = rules.AddItemInNewScene(Root, typeof(Entity), 1);

            var scene = Assert.IsType<Layer>(Root.ManagerData.Items[1]);
            Assert.Equal(new IControl[] { a, scene, b }, Root.ManagerData.Items);
            Assert.Same(content, Assert.Single(scene.ModelEntityManager.ManagerData.Items));
            Assert.Equal(1, undo.StepCount);

            undo.Undo();
            Assert.Equal(new IControl[] { a, b }, Root.ManagerData.Items);
        }
    }

    [Fact]
    public void GroupItems_Undo_PutsTheItemsBack()
    {
        var a = AddGroup(Root, 1);
        var b = AddGroup(Root, 2);
        var c = AddGroup(Root, 3);
        undo.Clear();

        rules.GroupItems(Root, [b, c], b);
        Assert.Equal(1, undo.StepCount);
        undo.Undo();

        Assert.Equal(new IControl[] { a, b, c }, Root.ManagerData.Items);
        Assert.Equal(2, b.SelectedOutput.Value);
        Assert.Equal(3, c.SelectedOutput.Value);
    }

    [Fact]
    public void GroupItems_AtTheRoot_GivesTheGroupTheOutputOfTheFrontItem()
    {
        var b = AddGroup(Root, 2);
        var c = AddGroup(Root, 3);

        var group = Assert.IsType<Composition>(rules.GroupItems(Root, [c, b], c));

        Assert.Equal(2, group.SelectedOutput.Value);
        Assert.Equal(0, b.SelectedOutput.Value);
        Assert.Equal(0, c.SelectedOutput.Value);
    }

    [Fact]
    public void GroupItems_AFilterInFront_GivesTheGroupTheOutputOfTheFirstComposable()
    {
        Root.Edits.AddItem(typeof(Blur));
        var filter = Root.ManagerData.Items[^1];
        var b = AddGroup(Root, 2);
        var c = AddGroup(Root, 3);

        var group = Assert.IsType<Composition>(rules.GroupItems(Root, [filter, b, c], b));

        Assert.Equal(new IControl[] { filter, b, c }, group.LayerManager.ManagerData.Items);
        Assert.Equal(2, group.SelectedOutput.Value);
    }

    [Fact]
    public void GroupItems_InAGroup_GivesTheNewGroupOutputZero()
    {
        var root = AddGroup(Root, 3);
        var x = AddGroup(root.LayerManager, 0);
        var y = AddGroup(root.LayerManager, 0);

        var group = Assert.IsType<Composition>(rules.GroupItems(root.LayerManager, [x, y], x));

        Assert.Equal(new IControl[] { group }, root.LayerManager.ManagerData.Items);
        Assert.Equal(0, group.SelectedOutput.Value);
    }

    [Fact]
    public void GroupItems_AnItemOfAnotherStack_ChangesNothing()
    {
        var a = AddGroup(Root, 1);
        var b = AddGroup(Root, 2);
        var nested = AddGroup(a.LayerManager, 0);
        undo.Clear();

        Assert.Null(rules.GroupItems(Root, [b, nested], b));
        Assert.Null(rules.GroupItems(Root, [b, nested], b));

        Assert.Equal(new IControl[] { a, b }, Root.ManagerData.Items);
        Assert.Equal(new IControl[] { nested }, a.LayerManager.ManagerData.Items);
        Assert.Equal(0, undo.StepCount);
    }

    [Fact]
    public void MoveItem_ToTheRoot_KeepsTheShownOutput()
    {
        var root = AddGroup(Root, 3);
        var nested = AddGroup(root.LayerManager, 0);

        var result = rules.MoveItem(nested, root.LayerManager, Root, 1);

        Assert.True(result.Moved);
        Assert.Equal(new IControl[] { root, nested }, Root.ManagerData.Items);
        Assert.Equal(3, nested.SelectedOutput.Value);
    }

    [Fact]
    public void MoveItem_ToTheRootFromOutputZero_GivesOutputOne()
    {
        var root = AddGroup(Root, 0);
        var nested = AddGroup(root.LayerManager, 0);

        rules.MoveItem(nested, root.LayerManager, Root, 1);

        Assert.Equal(new IControl[] { root, nested }, Root.ManagerData.Items);
        Assert.Equal(1, nested.SelectedOutput.Value);
        Assert.Equal(0, root.SelectedOutput.Value);
    }

    [Fact]
    public void MoveItem_IntoAGroup_ClearsTheOutput()
    {
        var root = AddGroup(Root, 3);
        var other = AddGroup(Root, 5);

        rules.MoveItem(other, Root, root.LayerManager, 0);

        Assert.Equal(new IControl[] { other }, root.LayerManager.ManagerData.Items);
        Assert.Equal(0, other.SelectedOutput.Value);
    }

    [Fact]
    public void MoveItem_IntoAGroupWithAnotherUseAtTheRoot_KeepsTheOutput()
    {
        var root = AddGroup(Root, 3);
        var nested = AddGroup(root.LayerManager, 0);
        var shared = AddGroup(Root, 5);
        root.LayerManager.Collection.InsertItem(shared, 0);

        rules.MoveItem(shared, root.LayerManager, nested.LayerManager, 0);

        Assert.Equal(new IControl[] { shared }, nested.LayerManager.ManagerData.Items);
        Assert.Equal(5, shared.SelectedOutput.Value);
    }

    [Fact]
    public void MoveItem_Undo_GivesTheOldOutputBack()
    {
        var root = AddGroup(Root, 3);
        var other = AddGroup(Root, 5);
        undo.Clear();

        rules.MoveItem(other, Root, root.LayerManager, 0);
        Assert.Equal(1, undo.StepCount);
        undo.Undo();

        Assert.Equal(new IControl[] { root, other }, Root.ManagerData.Items);
        Assert.Empty(root.LayerManager.ManagerData.Items);
        Assert.Equal(5, other.SelectedOutput.Value);
    }

    [Fact]
    public void MoveItem_ThatIsNotDone_WritesNoOutput()
    {
        var other = AddGroup(Root, 5);
        undo.Clear();

        Assert.False(rules.MoveItem(other, Root, Root, 0).Moved);
        Assert.False(rules.MoveItem(other, Root, Root, 0).Moved);

        Assert.Equal(5, other.SelectedOutput.Value);
        Assert.Equal(0, undo.StepCount);
    }
}
