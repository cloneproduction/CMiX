// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Specialized;
using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Drop;

// A drop at an item that left the project, or of an item that left it, moves nothing and says why.
public class TreeDropTests
{
    private const string PlaceLeft = "The place is no longer in the project";
    private const string ItemLeft = "The item is no longer in the project";

    // The first scene of the group A holds the entities E1 and E2.
    private readonly Scene scene = CreateScene([3, 1], AddEntities);

    private static void AddEntities(Scene scene)
    {
        foreach (var name in new[] { "E1", "E2" })
        {
            scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
            ((IPrefab)scene.Layer.ModelEntityManager.ManagerData.Items[^1]).Name.Value = name;
        }
    }

    private TreeDrop DropOfScene() =>
        new(scene.DropRules, scene.Provider.GetRequiredService<Log>(), scene.Provider.GetRequiredService<StackRules>(), scene.Provider.GetRequiredService<TransactionManager>());

    private TreeNode Root => scene.NodeA.Parent!;

    private TreeNode EntityAt(int index) => scene.Rows<EntitiesGroup>(0)[index];

    private IControl[] Entities => [.. scene.Layer.ModelEntityManager.ManagerData.Items];

    private TreeNode RemovedLayerNode()
    {
        var node = scene.LayerNodeOfA(2);
        node.Header = "S3";
        scene.A.LayerManager.Edits.RemoveItem(node.Item!);
        return node;
    }

    private TreeNode RemovedEntityNode()
    {
        var node = EntityAt(0);
        scene.Layer.ModelEntityManager.Edits.RemoveItem(node.Item!);
        return node;
    }

    private string LoggedText() => Assert.IsType<LogEntry>(scene.Provider.GetRequiredService<Log>().Latest).Text.ReplaceLineEndings("\n");

    [AvaloniaFact]
    public void Move_ATargetThatLeftTheProject_MovesNothingAndTheNextMoveWorks()
    {
        var drop = DropOfScene();
        var entity = EntityAt(0);
        var before = Entities;
        var removed = RemovedLayerNode();

        var first = drop.Move(Root, entity, removed, DropPosition.Inside);
        var second = drop.Move(Root, entity, removed, DropPosition.Inside);

        Assert.Equal([PlaceLeft, PlaceLeft], [first.Outcome.Reason, second.Outcome.Reason]);
        Assert.Null(second.MovedNode);
        Assert.Equal(before, Entities);

        var next = drop.Move(Root, entity, scene.LayerNodeOfA(1), DropPosition.Inside);

        Assert.True(next.Outcome.Moved);
        Assert.Same(before[0], Assert.Single(scene.LayerOfA(1).ModelEntityManager.ManagerData.Items));
    }

    [AvaloniaFact]
    public void Move_ASourceThatLeftTheProject_MovesNothing()
    {
        var removed = RemovedEntityNode();

        var move = DropOfScene().Move(Root, removed, scene.LayerNodeOfA(1), DropPosition.Inside);

        Assert.Equal(ItemLeft, move.Outcome.Reason);
        Assert.Null(move.MovedNode);
        Assert.Empty(scene.LayerOfA(1).ModelEntityManager.ManagerData.Items);
    }

    // The two entities are in one list, so without the check the entry counts as an entry that stays in its place.
    [AvaloniaFact]
    public void MoveBlock_ANeighborThatLeftTheProject_GivesTheRefusal()
    {
        var removed = RemovedEntityNode();

        var move = DropOfScene().MoveBlock(Root, [EntityAt(0)], removed, DropPosition.Before);

        Assert.Equal(PlaceLeft, move.Refusal?.Outcome.Reason);
        Assert.Empty(move.MovedNodes);
        Assert.Single(Entities);
    }

    [AvaloniaFact]
    public void MoveBlock_OneEntryThatLeftTheProject_MovesNoEntry()
    {
        var first = EntityAt(0);
        var second = EntityAt(1);
        scene.Layer.ModelEntityManager.Edits.RemoveItem(second.Item!);

        var move = DropOfScene().MoveBlock(Root, [first, second], scene.LayerNodeOfA(1), DropPosition.Inside);

        Assert.Equal(ItemLeft, move.Refusal?.Outcome.Reason);
        Assert.Empty(move.MovedNodes);
        Assert.Same(first.Item, Assert.Single(Entities));
    }

    private static void FailOnChange(object? sender, NotifyCollectionChangedEventArgs e) => throw new InvalidOperationException("The list is broken.");

    // The number of undo steps does not change, so the next Undo does not touch the entities.
    private void AssertAFailedDropChangesNothing(PrefabManager broken, NotifyCollectionChangedEventHandler fail, Action dropAction)
    {
        var undo = scene.Provider.GetRequiredService<UndoManager>();
        var before = Entities;
        var steps = undo.StepCount;

        broken.ManagerData.Items.CollectionChanged += fail;
        Assert.Throws<InvalidOperationException>(dropAction);
        broken.ManagerData.Items.CollectionChanged -= fail;

        Assert.Equal(before, Entities);
        Assert.Empty(scene.LayerOfA(1).ModelEntityManager.ManagerData.Items);
        Assert.Equal(before, scene.Rows<EntitiesGroup>(0).Select(node => node.Item));
        Assert.Equal(steps, undo.StepCount);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Drop_AListThatThrows_KeepsTheEntityInItsListOnly(bool isNewListBroken)
    {
        var broken = isNewListBroken ? scene.LayerOfA(1) : scene.Layer;
        var entity = EntityAt(0);

        AssertAFailedDropChangesNothing(broken.ModelEntityManager, FailOnChange, () => scene.Tree.Drops.Drop(entity, scene.LayerNodeOfA(1), DropPosition.Inside));
    }

    [AvaloniaFact]
    public void DropBlock_AnErrorAtTheSecondEntry_TakesTheFirstEntryBack()
    {
        var first = EntityAt(0);
        var second = EntityAt(1);

        scene.Tree.Selection.SelectedNode = first;

        void FailOnTheSecond(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems?.Contains(second.Item) == true)
                FailOnChange(sender, e);
        }

        AssertAFailedDropChangesNothing(scene.LayerOfA(1).ModelEntityManager, FailOnTheSecond,
            () => scene.Tree.Drops.DropBlock([first, second], first, scene.LayerNodeOfA(1), DropPosition.Inside));
        Assert.Same(first.Item, scene.Tree.Selection.SelectedNode?.Item);
    }

    [AvaloniaFact]
    public void DropBlock_ATargetThatLeftTheProject_LogsThePlace()
    {
        var entity = EntityAt(0);
        var removed = RemovedLayerNode();

        scene.Tree.Drops.DropBlock([entity], entity, removed, DropPosition.Inside);
        Assert.Equal($"Cannot move \"E1\" to \"S3\".\n{PlaceLeft}.", LoggedText());

        LanguageScope.RunInChinese(() => scene.Tree.Drops.DropBlock([entity], entity, removed, DropPosition.Inside));
        Assert.Equal("无法将\"E1\"移到\"S3\"。\n目标位置已不在项目中。", LoggedText());
    }

    [AvaloniaFact]
    public void DropBlock_ASourceThatLeftTheProject_LogsTheItem()
    {
        scene.LayerNodeOfA(1).Header = "S2";
        var removed = RemovedEntityNode();

        scene.Tree.Drops.DropBlock([removed], removed, scene.LayerNodeOfA(1), DropPosition.Inside);
        Assert.Equal($"Cannot move \"E1\" to \"S2\".\n{ItemLeft}.", LoggedText());

        LanguageScope.RunInChinese(() => scene.Tree.Drops.DropBlock([removed], removed, scene.LayerNodeOfA(1), DropPosition.Inside));
        Assert.Equal("无法将\"E1\"移到\"S2\"。\n该条目已不在项目中。", LoggedText());
    }
}
