// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Drop;

// The drop table of the tree: every kind of item on every kind of place, with the result of the real drop.
public partial class TreeDropRulesTests
{
    // Group A on output 2: scene A1, scene A2, group N with scene N1, texture TA and filter FA.
    // Group B on output 3: scene B1 and scene B2.
    // A1 and B1 each hold one own filter, one entity with two modifiers and a texture, one camera, one light and one Alpha.
    private static Scene CreateTableScene() => TreeScenes.Opened(CreateScene([2, 2], FillTable));

    private static void FillTable(Scene scene)
    {
        Name(scene.A, "A").SelectedOutput.Value = 2;
        Name(scene.B, "B").SelectedOutput.Value = 3;
        FillScene(Name(scene.LayerOfA(0), "A1"), "A");
        Name(scene.LayerOfA(1), "A2");
        FillScene(Name(TreeScenes.LayerOfB(scene, 0), "B1"), "B");
        Name(TreeScenes.LayerOfB(scene, 1), "B2");

        var nested = Name((Composition)Add(scene.A.LayerManager, typeof(Composition)), "N");
        Name((Layer)Add(nested.LayerManager, typeof(Layer)), "N1");
        Name(Add(scene.A.LayerManager, typeof(CheckerBoard)), "TA");
        Name(Add(scene.A.LayerManager, typeof(Blur)), "FA");
    }

    private static void FillScene(Layer layer, string letter)
    {
        var entity = (Entity)Name(Add(layer.ModelEntityManager, typeof(Entity)), "E" + letter);
        Name(Add(entity.ModifierManager, typeof(TranslateModifier)), "M" + letter);
        Name(Add(entity.ModifierManager, typeof(ScaleModifier)), "S" + letter);
        Name(Add(entity.Texture.DiffuseTexture.TextureManager, typeof(CheckerBoard)), "TE" + letter);
        Name(Add(layer.CameraManager, typeof(Camera)), "C" + letter);
        Name(Add(layer.LightManager, typeof(LightEntity)), "L" + letter);
        Name(Add(layer.TextureModifierManager, typeof(Blur)), "F" + letter + "1");
        Name(Add(layer.ModifierManager, typeof(AlphaModifier)), "Alpha" + letter + "1");
    }

    private static IControl Add(PrefabManager list, Type type)
    {
        list.Edits.AddItem(type);
        return list.ManagerData.Items[^1];
    }

    private static T Name<T>(T item, string name) where T : IControl
    {
        ((IPrefab)item).Name.Value = name;
        return item;
    }

    private static TreeNode NodeOf(Scene scene, string name) => scene.All().First(node => node.Item is not null && node.Header == name);

    private static TreeNode DraggedOf(Scene scene, string dragged) => NodeOf(scene, dragged switch
    {
        "group" => "A",
        "scene" => "A2",
        "texture" => "TA",
        "filter" => "FA",
        "own filter" => "FA1",
        "entity" => "EA",
        "camera" => "CA",
        "light" => "LA",
        "modifier" => "MA",
        _ => "AlphaA1"
    });

    private sealed record DropAt(TreeNode Target, DropPosition Position);

    private static DropAt PlaceOf(Scene scene, string dragged, string place) => place switch
    {
        "between rows of a group" => new(NodeOf(scene, "B2"), DropPosition.Before),
        "between rows of the root" => new(NodeOf(scene, "B"), DropPosition.After),
        "onto a group" => new(NodeOf(scene, "B"), DropPosition.Inside),
        "onto a scene" => new(NodeOf(scene, "B1"), DropPosition.Inside),
        "onto an entity" => new(NodeOf(scene, "EB"), DropPosition.Inside),
        "onto a texture" => new(NodeOf(scene, "TEB"), DropPosition.Inside),
        "onto a filter" => new(NodeOf(scene, "FB1"), DropPosition.Inside),
        "onto a camera" => new(NodeOf(scene, "CB"), DropPosition.Inside),
        "onto a light" => new(NodeOf(scene, "LB"), DropPosition.Inside),
        "after the next row of its list" => new(NodeOf(scene, "SA"), DropPosition.After),
        _ => new(NodeOf(scene, OwnKindOf(dragged)), DropPosition.Before)
    };

    // The row of B of the same kind as the dragged row.
    private static string OwnKindOf(string dragged) => dragged switch
    {
        "texture" => "TEB",
        "filter" => "FB1",
        "entity" => "EB",
        "camera" => "CB",
        "light" => "LB",
        _ => "MB"
    };

    private static string ListName(TreeList list)
    {
        if (list.OwnerItem is Project)
            return "the root";

        var owner = ((IPrefab)list.OwnerItem).Name.Value;
        return list.OwnerItem is IStack stack && ReferenceEquals(stack.Stack, list.Manager)
            ? $"the stack of {owner}"
            : $"the {Scene.KindNameOf(list).ToLowerInvariant()} of {owner}";
    }

    // What the drop did to the model, in words.
    private static string ResultOf(Scene scene, IControl item, PrefabManager from, int fromIndex, IReadOnlySet<IControl> before, string? reason, DropPosition position)
    {
        if (scene.Undo.StepCount == 0)
            return position == DropPosition.Inside && reason is not null ? $"refused: {reason}" : "refused";

        var nodes = scene.All().Where(node => ReferenceEquals(node.Item, item)).ToArray();
        if (!from.ManagerData.Items.Contains(item))
        {
            var node = Assert.Single(nodes);
            if (node.List!.OwnerItem is Layer made && !before.Contains(made))
            {
                var sceneNode = scene.All().First(row => ReferenceEquals(row.Item, made));
                return $"new scene in {ListName(sceneNode.List!)} at {sceneNode.IndexInOwner}";
            }

            return $"moved to {ListName(node.List)} at {node.IndexInOwner}";
        }

        if (nodes.FirstOrDefault(node => !ReferenceEquals(node.Owner, from)) is { } other)
            return $"also in {ListName(other.List!)} at {other.IndexInOwner}";

        if (from.ManagerData.Items.IndexOf(item) != fromIndex)
            return $"moved in its list to {from.ManagerData.Items.IndexOf(item)}";

        if (scene.All().FirstOrDefault(node => node.Item is { } added && !before.Contains(added) && added.GetType() == item.GetType()) is { } copy)
            return $"copied to {ListName(copy.List!)} at {copy.IndexInOwner}";

        return "changed nothing";
    }

    private static IReadOnlySet<IControl> ItemsOf(Scene scene) =>
        scene.All().Select(node => node.Item).OfType<IControl>().ToHashSet<IControl>(ReferenceEqualityComparer.Instance);

    public static TheoryData<string, string, string> Table => new()
    {
        { "group", "between rows of a group", "moved to the stack of B at 1" },
        { "group", "between rows of the root", "moved in its list to 1" },
        { "group", "onto a group", "moved to the stack of B at 2" },
        { "group", "onto a scene", "refused: Cannot put Group in Scene" },
        { "group", "onto an entity", "also in the textures of EB at 1" },

        { "scene", "between rows of a group", "moved to the stack of B at 1" },
        { "scene", "between rows of the root", "moved to the root at 2" },
        { "scene", "onto a group", "moved to the stack of B at 2" },
        { "scene", "onto a scene", "refused: Cannot put Scene in Scene" },
        { "scene", "onto an entity", "also in the textures of EB at 1" },

        { "texture", "between rows of a group", "moved to the stack of B at 1" },
        { "texture", "between rows of the root", "moved to the root at 2" },
        { "texture", "onto a group", "moved to the stack of B at 2" },
        { "texture", "onto a scene", "refused: Cannot put Texture in Scene" },
        { "texture", "onto an entity", "moved to the textures of EB at 1" },
        { "texture", "between rows of its own kind", "moved to the textures of EB at 0" },

        { "filter", "between rows of a group", "moved to the stack of B at 1" },
        { "filter", "between rows of the root", "moved to the root at 2" },
        { "filter", "onto a group", "moved to the stack of B at 0" },
        { "filter", "onto a scene", "moved to the filters of B1 at 1" },
        { "filter", "onto an entity", "refused: Cannot put Filter in Entity" },
        { "filter", "between rows of its own kind", "moved to the filters of B1 at 0" },
        { "own filter", "between rows of a group", "moved to the stack of B at 1" },
        { "own filter", "onto a scene", "moved to the filters of B1 at 1" },

        { "entity", "between rows of a group", "new scene in the stack of B at 1" },
        { "entity", "between rows of the root", "new scene in the root at 2" },
        { "entity", "onto a group", "new scene in the stack of B at 2" },
        { "entity", "onto a scene", "moved to the entities of B1 at 1" },
        { "entity", "onto an entity", "refused: Cannot put Entity in Entity" },
        { "entity", "between rows of its own kind", "moved to the entities of B1 at 0" },

        { "camera", "between rows of a group", "new scene in the stack of B at 1" },
        { "camera", "between rows of the root", "new scene in the root at 2" },
        { "camera", "onto a group", "new scene in the stack of B at 2" },
        { "camera", "onto a scene", "moved to the cameras of B1 at 1" },
        { "camera", "onto an entity", "refused: Cannot put Camera in Entity" },
        { "camera", "between rows of its own kind", "moved to the cameras of B1 at 0" },

        { "light", "between rows of a group", "new scene in the stack of B at 1" },
        { "light", "between rows of the root", "new scene in the root at 2" },
        { "light", "onto a group", "new scene in the stack of B at 2" },
        { "light", "onto a scene", "moved to the lights of B1 at 1" },
        { "light", "onto an entity", "refused: Cannot put Light in Entity" },
        { "light", "between rows of its own kind", "moved to the lights of B1 at 0" },

        { "modifier", "between rows of a group", "refused" },
        { "modifier", "between rows of the root", "refused" },
        { "modifier", "onto a group", "refused: Cannot put Translate modifier in Group" },
        { "modifier", "onto a scene", "refused: Cannot put Translate modifier in Scene" },
        { "modifier", "onto an entity", "copied to the modifiers of EB at 2" },
        { "modifier", "between rows of its own kind", "copied to the modifiers of EB at 0" },
        { "modifier", "after the next row of its list", "moved in its list to 1" },
        { "modifier of a scene", "onto a group", "copied to the modifiers of B at 0" },
        { "modifier of a scene", "onto a scene", "copied to the modifiers of B1 at 1" },
        { "modifier of a scene", "onto an entity", "refused: Cannot put Alpha modifier in Entity" },

        // The places that the table does not have: as before the table.
        { "filter", "onto a texture", "moved to the filters of TEB at 0" },
        { "group", "onto a texture", "refused" },
        { "texture", "onto a texture", "refused" },
        { "entity", "onto a texture", "refused" },
        { "filter", "onto a filter", "refused" },
        { "texture", "onto a filter", "refused" },
        { "entity", "onto a filter", "refused" },
        { "entity", "onto a camera", "refused" },
        { "filter", "onto a camera", "refused" },
        { "camera", "onto a light", "refused" },
    };

    [AvaloniaTheory]
    [MemberData(nameof(Table))]
    public void Drop_EveryKindOnEveryRow_GivesTheResultOfTheTable(string dragged, string place, string result)
    {
        var scene = CreateTableScene();
        var source = DraggedOf(scene, dragged);
        var at = PlaceOf(scene, dragged, place);
        var item = source.Item!;
        var from = source.Owner!;
        var fromIndex = source.IndexInOwner;
        var before = ItemsOf(scene);
        var reason = scene.DropRules.BlockReason(source, at.Target);
        scene.ClearUndo();

        scene.Tree.Drops.Drop(source, at.Target, at.Position);

        Assert.Equal(result, ResultOf(scene, item, from, fromIndex, before, reason, at.Position));
    }

    // A1 holds EA, and A holds N: the drop would put the item inside itself.
    [AvaloniaTheory]
    [InlineData("A1", "EA", "\"EA\" cannot take \"A1\"")]
    [InlineData("A", "EA", "\"EA\" cannot take \"A\"")]
    [InlineData("A", "N", "\"N\" cannot take \"A\"")]
    public void Drop_AGroupOrASceneOnARowThatItHolds_IsRefusedWithAText(string dragged, string target, string text)
    {
        var scene = CreateTableScene();
        var source = NodeOf(scene, dragged);
        var onto = NodeOf(scene, target);
        var before = StateOf(scene);
        scene.ClearUndo();

        Assert.Equal(text, scene.DropRules.BlockReason(source, onto));
        Assert.False(scene.Tree.Drag.CanDrop(source, onto, DropPosition.Inside));
        scene.Tree.Drops.Drop(source, onto, DropPosition.Inside);
        scene.Tree.Drops.Drop(source, onto, DropPosition.Inside);

        Assert.Equal(before, StateOf(scene));
        Assert.Equal(0, scene.Undo.StepCount);
    }

    [Fact]
    public void Drop_ARootTextureOntoAnEntity_ClearsItsOutputInOneUndoStep()
    {
        var scene = TreeScenes.Opened(CreateScene([2, 2], filled =>
        {
            FillTable(filled);
            ((CheckerBoard)Name(Add(filled.Project.CompositionManager, typeof(CheckerBoard)), "TR")).SelectedOutput.Value = 4;
        }));
        var texture = (CheckerBoard)NodeOf(scene, "TR").Item!;
        var entity = (Entity)NodeOf(scene, "EB").Item!;
        scene.ClearUndo();

        scene.Tree.Drops.Drop(NodeOf(scene, "TR"), NodeOf(scene, "EB"), DropPosition.Inside);

        Assert.Contains(texture, entity.Texture.DiffuseTexture.TextureManager.ManagerData.Items);
        Assert.DoesNotContain(texture, scene.Project.CompositionManager.ManagerData.Items);
        Assert.Equal(0, texture.SelectedOutput.Value);
        Assert.Equal(1, scene.Undo.StepCount);

        scene.Undo.Undo();

        Assert.Contains(texture, scene.Project.CompositionManager.ManagerData.Items);
        Assert.Equal(4, texture.SelectedOutput.Value);
    }

    // The entity of B wears N, so B would hold itself inside N.
    [AvaloniaFact]
    public void Drop_AGroupIntoAGroupThatItsEntityWears_IsRefusedWithAText()
    {
        var scene = CreateTableScene();
        var worn = NodeOf(scene, "N");
        ((Entity)NodeOf(scene, "EB").Item!).Texture.DiffuseTexture.TextureManager.Edits.AddExistingItem(worn.Item!);
        var source = NodeOf(scene, "B");
        scene.ClearUndo();

        Assert.Equal("\"N\" cannot take \"B\"", scene.DropRules.BlockReason(source, worn));
        Assert.False(scene.Tree.Drag.CanDrop(source, worn, DropPosition.Inside));
        scene.Tree.Drops.Drop(source, worn, DropPosition.Inside);
        scene.Tree.Drops.Drop(source, worn, DropPosition.Inside);

        Assert.Same(source.Item, scene.Project.CompositionManager.ManagerData.Items[1]);
        Assert.Equal(0, scene.Undo.StepCount);
    }

    // The entity of A1 shows under A2 too, so it cannot leave the stack of A.
    [AvaloniaTheory]
    [InlineData("between rows of a group")]
    [InlineData("between rows of the root")]
    [InlineData("onto a group")]
    [InlineData("onto a scene")]
    public void Drop_ASharedEntityOutOfItsStack_IsRefused(string place)
    {
        var scene = CreateTableScene();
        scene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem((IPrefab)NodeOf(scene, "EA").Item!);
        var source = NodeOf(scene, "EA");
        var at = PlaceOf(scene, "entity", place);
        var before = StateOf(scene);
        scene.ClearUndo();

        scene.Tree.Drops.Drop(source, at.Target, at.Position);
        scene.Tree.Drops.Drop(source, at.Target, at.Position);

        Assert.Equal(before, StateOf(scene));
        Assert.Equal(0, scene.Undo.StepCount);
    }

    // A new scene in its own stack is no way out of the stack, so the shared entity can go.
    [Fact]
    public void Drop_ASharedEntityBetweenRowsOfItsOwnStack_MakesANewScene()
    {
        var scene = CreateTableScene();
        var entity = NodeOf(scene, "EA").Item!;
        scene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem((IPrefab)entity);

        scene.Tree.Drops.Drop(NodeOf(scene, "EA"), NodeOf(scene, "N"), DropPosition.Before);

        var made = Assert.IsType<Layer>(scene.A.LayerManager.ManagerData.Items[2]);
        Assert.Same(entity, Assert.Single(made.ModelEntityManager.ManagerData.Items));
        Assert.DoesNotContain(entity, scene.LayerOfA(0).ModelEntityManager.ManagerData.Items);
        Assert.Contains(entity, scene.LayerOfA(1).ModelEntityManager.ManagerData.Items);
        Assert.Same(entity, scene.Tree.Selection.SelectedNode!.Item);
        Assert.Same(made, scene.Tree.Selection.SelectedNode.Parent!.Item);
    }

    // A2 also holds EA, and its row of EA comes first in the tree. The next entity of the block lands after the row of the new scene.
    [Fact]
    public void DropBlock_ASharedEntityAndAnotherBetweenRowsOfTheirStack_PutsBothIntoTheNewScene()
    {
        var scene = TreeScenes.Opened(CreateScene([2, 2], filled =>
        {
            FillTable(filled);
            Name(Add(filled.LayerOfA(0).ModelEntityManager, typeof(Entity)), "EX");
        }));
        var entity = NodeOf(scene, "EA").Item!;
        var other = NodeOf(scene, "EX").Item!;
        scene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem((IPrefab)entity);
        var block = new[] { NodeOf(scene, "EA"), NodeOf(scene, "EX") };

        scene.Tree.Drops.DropBlock(block, block[0], NodeOf(scene, "N"), DropPosition.Before);

        var made = Assert.IsType<Layer>(scene.A.LayerManager.ManagerData.Items[2]);
        Assert.Equal(new[] { entity, other }, made.ModelEntityManager.ManagerData.Items);
        Assert.Same(entity, Assert.Single(scene.LayerOfA(1).ModelEntityManager.ManagerData.Items));
        Assert.Empty(scene.LayerOfA(0).ModelEntityManager.ManagerData.Items);
        Assert.Same(made, scene.Tree.Selection.SelectedNode!.Parent!.Item);
    }

    // EB wears TEB, then T2. The place of the drop is the place of the worn row.
    [Theory]
    [InlineData("group", DropPosition.Before, 0)]
    [InlineData("group", DropPosition.After, 1)]
    [InlineData("scene", DropPosition.Before, 0)]
    public void Drop_AGroupOrASceneNextToATextureRowOfAnEntity_IsWornAtThatPlaceInOneUndoStep(string dragged, DropPosition position, int index)
    {
        var scene = TreeScenes.Opened(CreateScene([2, 2], filled =>
        {
            FillTable(filled);
            var entity = (Entity)TreeScenes.LayerOfB(filled, 0).ModelEntityManager.ManagerData.Items[0];
            Name(Add(entity.Texture.DiffuseTexture.TextureManager, typeof(CheckerBoard)), "T2");
        }));
        var source = DraggedOf(scene, dragged);
        var item = source.Item!;
        var stack = source.Owner!;
        var textures = NodeOf(scene, "TEB").Owner!;
        var before = textures.ManagerData.Items.ToArray();
        scene.ClearUndo();

        scene.Tree.Drops.Drop(source, NodeOf(scene, "TEB"), position);

        Assert.Equal(index, textures.ManagerData.Items.IndexOf(item));
        Assert.Equal(3, textures.ManagerData.Items.Count);
        Assert.Contains(item, stack.ManagerData.Items);
        Assert.Equal(1, scene.Undo.StepCount);

        scene.Undo.Undo();

        Assert.Equal(before, textures.ManagerData.Items);
    }

    // The worn row of N under EB.
    private static TreeNode WornRowOf(Scene scene, string name) =>
        scene.All().First(node => node.Item is not null && node.Header == name && !node.IsInStack);

    // N is in the stack of A, and EB wears it. Its worn row would put it into a second stack.
    [AvaloniaTheory]
    [InlineData("onto a group")]
    [InlineData("between rows of a group")]
    [InlineData("between rows of the root")]
    public void Drop_AWornGroupRowIntoASecondStack_IsRefused(string place)
    {
        var scene = CreateTableScene();
        var group = NodeOf(scene, "N").Item!;
        var textures = NodeOf(scene, "TEB").Owner!;
        textures.Edits.AddExistingItem(group);
        var worn = WornRowOf(scene, "N");
        var at = PlaceOf(scene, "group", place);
        var before = StateOf(scene);
        scene.ClearUndo();

        Assert.False(scene.Tree.Drag.CanDrop(worn, at.Target, at.Position));
        scene.Tree.Drops.Drop(worn, at.Target, at.Position);
        scene.Tree.Drops.Drop(worn, at.Target, at.Position);

        Assert.Equal(before, StateOf(scene));
        Assert.Contains(group, textures.ManagerData.Items);
        Assert.Contains(group, scene.A.LayerManager.ManagerData.Items);
        Assert.Equal(0, scene.Undo.StepCount);
    }

    [AvaloniaFact]
    public void BlockReason_AWornGroupRowOntoAGroupOfAnotherStack_NamesTheStackThatHoldsIt()
    {
        var scene = CreateTableScene();
        NodeOf(scene, "TEB").Owner!.Edits.AddExistingItem(NodeOf(scene, "N").Item!);
        var worn = WornRowOf(scene, "N");

        Assert.Equal("\"N\" is already in \"A\"", scene.DropRules.BlockReason(worn, NodeOf(scene, "B")));
        Assert.Null(scene.DropRules.BlockReason(NodeOf(scene, "N"), NodeOf(scene, "B")));
    }

    // A group that only an entity wears is in no stack, so a stack can take it.
    [Fact]
    public void Drop_AWornGroupRowThatNoStackHolds_MovesIntoTheStack()
    {
        var scene = CreateTableScene();
        var group = NodeOf(scene, "N").Item!;
        var textures = NodeOf(scene, "TEB").Owner!;
        textures.Edits.AddExistingItem(group);
        scene.A.LayerManager.Edits.RemoveItem(group);
        var worn = WornRowOf(scene, "N");

        scene.Tree.Drops.Drop(worn, NodeOf(scene, "B"), DropPosition.Inside);

        Assert.Contains(group, scene.B.LayerManager.ManagerData.Items);
        Assert.DoesNotContain(group, textures.ManagerData.Items);
    }

    // The rows of the tree with the output of each composable, in tree order.
    private static string[] StateOf(Scene scene) =>
        scene.All().Select(node => $"{Depth(node)} {node.Header} {(node.Item as IComposable)?.SelectedOutput.Value}").ToArray();

    private static int Depth(TreeNode node) => node.Parent is null ? 0 : 1 + Depth(node.Parent);

    // The output is the output of the dragged composable after the drop, or of the new scene. -1 for an item with no output.
    public static TheoryData<string, string, int> UndoCases => new()
    {
        { "scene", "between rows of the root", 2 },
        { "scene", "onto a group", 0 },
        { "group", "onto a group", 0 },
        { "group", "onto an entity", 2 },
        { "filter", "onto a scene", -1 },
        { "texture", "between rows of the root", 2 },
        { "texture", "onto an entity", 0 },
        { "entity", "between rows of the root", 2 },
        { "entity", "onto a group", 0 },
        { "camera", "between rows of a group", 0 },
        { "modifier", "onto an entity", -1 },
    };

    [Theory]
    [MemberData(nameof(UndoCases))]
    public void Drop_UndoAndRedoTwoTimes_GivesThePlaceAndTheOutputEachTime(string dragged, string place, int output)
    {
        var scene = CreateTableScene();
        var source = DraggedOf(scene, dragged);
        var at = PlaceOf(scene, dragged, place);
        var item = source.Item!;
        var before = StateOf(scene);
        var items = ItemsOf(scene);
        scene.ClearUndo();

        scene.Tree.Drops.Drop(source, at.Target, at.Position);

        var after = StateOf(scene);
        Assert.Equal(1, scene.Undo.StepCount);
        Assert.NotEqual(before, after);
        Assert.Equal(output, OutputAfterDrop(scene, item, items));

        for (var time = 0; time < 2; time++)
        {
            scene.Undo.Undo();
            Assert.Equal(before, StateOf(scene));
            scene.Undo.Redo();
            Assert.Equal(after, StateOf(scene));
            Assert.Equal(output, OutputAfterDrop(scene, item, items));
        }
    }

    private static int OutputAfterDrop(Scene scene, IControl item, IReadOnlySet<IControl> before)
    {
        if (item is IComposable composable)
            return composable.SelectedOutput.Value;

        var made = scene.All().Select(node => node.Item).OfType<Layer>().FirstOrDefault(layer => !before.Contains(layer));
        return made?.SelectedOutput.Value ?? -1;
    }
}
