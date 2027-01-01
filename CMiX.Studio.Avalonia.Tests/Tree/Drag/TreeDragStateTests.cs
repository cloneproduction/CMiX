// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Drag;

// The marks of the entries during a drag: the reason of a refused drop, and the closed cards that lead to a place.
public class TreeDragStateTests
{
    // Group A holds scene S1. Group B holds scenes T1 and T2.
    private static Scene CreateScene() => TreeFixtures.CreateScene([1, 2]);

    // A scene cannot go onto T1 or T2, but it can go before or after them, so the closed group B leads to a place.
    [AvaloniaFact]
    public void BeginDrag_AClosedGroupWhoseRowsAreOnlyNeighbors_HasADropTargetBelow()
    {
        var scene = CreateScene();
        scene.NodeB.IsExpanded = false;

        scene.Tree.Drag.BeginDrag(scene.LayerNodeOfA(0));

        Assert.True(scene.NodeB.HasDropTargetBelow);
        Assert.False(scene.LayerNodeOfB(0).HasDropTargetBelow);

        scene.Tree.Drag.EndDrag();

        Assert.False(scene.NodeB.HasDropTargetBelow);
    }

    // The entries are marked after the events of the start, and cleared after the events of the end.
    [AvaloniaFact]
    public void IsDragging_TwoStartsAndTwoEnds_RaisesOnceEachInOrder()
    {
        var scene = CreateScene();
        var tree = scene.Tree;
        var events = new List<string>();
        tree.SearchCommands.FocusSearchCommand.CanExecuteChanged += (_, _) => events.Add("FocusSearch");
        tree.SearchCommands.ClearSearchCommand.CanExecuteChanged += (_, _) => events.Add("ClearSearch");
        tree.Drag.PropertyChanged += (_, e) => events.Add($"{e.PropertyName} {tree.Drag.IsDragging} {scene.NodeB.HasDropTargetBelow}");

        tree.Drag.BeginDrag(scene.LayerNodeOfA(0));
        tree.Drag.BeginDrag(scene.LayerNodeOfA(0));
        tree.Drag.EndDrag();
        tree.Drag.EndDrag();

        Assert.Equal(["IsDragging True False", "FocusSearch", "ClearSearch", "IsDragging False True", "FocusSearch", "ClearSearch"], events);
    }

    [AvaloniaFact]
    public void BeginDrag_ARowThatIsOnlyANeighbor_KeepsTheReasonOfADropOntoIt()
    {
        var scene = CreateScene();

        scene.Tree.Drag.BeginDrag(scene.LayerNodeOfA(0));

        Assert.Equal("Cannot put Scene in Scene", scene.LayerNodeOfB(0).DropBlockReason);
        Assert.Null(scene.NodeB.DropBlockReason);
    }

    // The scenes of B are no place for an entity that S2 of A also holds: the drop before or after them is refused.
    [AvaloniaFact]
    public void BeginDrag_AClosedGroupWhoseRowsRefuseTheNeighborDrop_HasNoDropTargetBelow()
    {
        var scene = TreeFixtures.CreateScene([2, 0], filled =>
        {
            filled.B.LayerManager.Edits.AddItem(typeof(CMiX.Core.Texturing.Sources.CheckerBoard));
            filled.LayerOfA(0).ModelEntityManager.Edits.AddItem(typeof(Entity));
            filled.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem((IPrefab)filled.LayerOfA(0).ModelEntityManager.ManagerData.Items[0]);
        });
        var entity = Scene.Rows<EntitiesGroup>(scene.LayerNodeOfA(0))[0];

        scene.Tree.Drag.BeginDrag(entity);

        Assert.False(scene.NodeB.HasDropTargetBelow);
    }
}
