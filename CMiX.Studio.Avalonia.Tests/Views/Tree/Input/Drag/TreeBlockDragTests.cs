// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Tree;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Entity = CMiX.Core.Entities.Entity;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree.Input.Drag;

// A drag of several selected entries of the tree: the entries move as one block and one undo step.
public class TreeBlockDragTests : IDisposable
{
    private const double PressX = 120;

    private readonly Scene scene = CreateScene([2], AddEntities);
    private readonly Window window;
    private readonly PanelProjectTree view;
    private Point last;

    // Layer 1 of A has four entities, layer 2 of A has one. Every card is open.
    public TreeBlockDragTests()
    {
        TestServiceProviderFactory.ExpandAll(scene.Tree);
        scene.Tree.Selection.SelectedNode = null;
        var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
        view = screen.View;
        window = screen.Window;
    }

    public void Dispose()
    {
        view.Grab.DetachFromWindow();
        window.Close();
    }

    private static void AddEntities(Scene scene)
    {
        for (var index = 0; index < 4; index++)
            scene.Layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        scene.LayerOfA(1).ModelEntityManager.Edits.AddItem(typeof(Entity));
    }

    private ProjectTree Tree => scene.Tree;

    private PanelTreeEntries Panel => view.Entries;

    private TreeDrag Drag => Assert.IsType<TreeDrag>(view.EntryDrag.Drag);

    private TreeNode EntityAt(int index) => scene.Rows<EntitiesGroup>(0)[index];

    private TreeNode EntityOfLayer2 => scene.Rows<EntitiesGroup>(1)[0];

    private IReadOnlyList<IControl> ItemsOfLayer(int index) => scene.LayerOfA(index).ModelEntityManager.ManagerData.Items;

    private Point InWindow(double x, double y) => Panel.TranslatePoint(new Point(x, y), window)!.Value;

    private double YOf(TreeNode node) => Panel.Layout.PlaceOf(TreeKeys.Of(node))!.Y + 16;

    private void Click(TreeNode node, RawInputModifiers modifiers)
    {
        TreeDragMouse.Render(window);
        window.Click(InWindow(PressX, YOf(node)), modifiers: modifiers);
    }

    private void MoveTo(double x, double y)
    {
        last = InWindow(x, y);
        TreeDragMouse.MoveTo(window, last);
    }

    private void Press(TreeNode node)
    {
        TreeDragMouse.Render(window);
        var y = YOf(node);
        window.MouseDown(InWindow(PressX, y), MouseButton.Left);
        MoveTo(PressX, y + 8);
    }

    private void MoveOnto(TreeCandidate candidate) =>
        MoveTo(PressX + (candidate.Place.Depth - Drag.Press.Depth) * 24, candidate.Place.Y + Drag.Press.GrabOffsetY);

    private void Release()
    {
        TreeDragMouse.Release(window, last);
        window.Settle();
    }

    private static bool IsBefore(TreeCandidate candidate, TreeNode node) =>
        ReferenceEquals(candidate.Slot.Target, node) && candidate.Slot.Position == DropPosition.Before;

    // Entities 1, 2 and 4 of layer 1, and entity 2 is the selected node.
    private IControl[] SelectThreeEntities()
    {
        Click(EntityAt(0), RawInputModifiers.None);
        Click(EntityAt(3), RawInputModifiers.Control);
        Click(EntityAt(1), RawInputModifiers.Control);
        scene.ClearUndo();
        return [EntityAt(0).Item!, EntityAt(1).Item!, EntityAt(3).Item!];
    }

    [AvaloniaFact]
    public void Release_ABlockOfThreeEntitiesInAnotherLayer_LandsThemInTreeOrderAsOneUndoStep()
    {
        var block = SelectThreeEntities();
        var kept = EntityAt(2).Item!;
        var other = EntityOfLayer2.Item!;

        Press(EntityAt(1));
        MoveOnto(Drag.Candidates.First(candidate => IsBefore(candidate, EntityOfLayer2)));
        Release();

        Assert.Equal(block.Append(other), ItemsOfLayer(1));
        Assert.Equal([kept], ItemsOfLayer(0));
        Assert.Equal(block, Tree.Selection.SelectedNodes.Select(node => node.Item!));
        Assert.Same(block[1], Tree.Selection.SelectedNode!.Item);
        Assert.All(Tree.Selection.SelectedNodes, node => Assert.Contains(EntryTree.FlashClass, Panel.EntryOf(node)!.Classes));

        scene.Undo.Undo();

        Assert.Equal([block[0], block[1], kept, block[2]], ItemsOfLayer(0));
        Assert.Equal([other], ItemsOfLayer(1));
        Assert.False(scene.Undo.CanUndo);
    }

    [AvaloniaFact]
    public void Move_ABlockDuringTheDrag_ShowsEveryEntryOfTheBlockAsDraggedOneAfterTheOther()
    {
        SelectThreeEntities();

        Press(EntityAt(1));
        var candidate = Drag.Candidates.First(candidate => IsBefore(candidate, EntityOfLayer2));
        MoveOnto(candidate);

        var look = Drag.Look!;
        var dragged = look.Entries.Where(entry => look.LightOf(entry.Key) == TreeEntryLight.Dragged).Select(entry => look.Layout.PlaceOf(entry.Key)!.Y).ToArray();
        var pitch = TreeSizes.Default.Pitch;
        Assert.Equal([candidate.Place.Y - pitch, candidate.Place.Y, candidate.Place.Y + pitch], dragged);
        view.EntryDrag.Cancel();
    }

    [AvaloniaFact]
    public void Press_ASetOfEntriesOfTwoKinds_DragsOnlyThePressedEntry()
    {
        Click(EntityAt(0), RawInputModifiers.None);
        Click(scene.LayerNodeOfA(1), RawInputModifiers.Control);
        Click(EntityAt(2), RawInputModifiers.Control);
        var moved = EntityAt(2).Item!;

        Press(EntityAt(2));
        Assert.False(Drag.Nodes.IsBlock);
        MoveOnto(Drag.Candidates.First(candidate => IsBefore(candidate, EntityOfLayer2)));
        Release();

        Assert.Equal([moved, ItemsOfLayer(1)[1]], ItemsOfLayer(1));
        Assert.Equal(3, ItemsOfLayer(0).Count);
        Assert.Equal([Tree.Selection.SelectedNode], Tree.Selection.SelectedNodes);
    }

    [AvaloniaFact]
    public void Track_OneItemOfTheBlockRemoved_EndsTheDragMovesNothingAndTheNextDragWorks()
    {
        var block = SelectThreeEntities();
        Press(EntityAt(1));
        MoveOnto(Drag.Candidates.First(candidate => IsBefore(candidate, EntityOfLayer2)));

        scene.Layer.ModelEntityManager.Edits.RemoveItem(block[2]);
        window.Settle();
        Assert.False(view.EntryDrag.IsDragging);
        Assert.False(Tree.Drag.IsDragging);

        Release();
        Assert.Equal(3, ItemsOfLayer(0).Count);
        Assert.Single(ItemsOfLayer(1));

        Click(EntityAt(0), RawInputModifiers.None);
        Click(EntityAt(1), RawInputModifiers.Control);
        Press(EntityAt(1));
        Assert.True(Drag.Nodes.IsBlock);
        MoveOnto(Drag.Candidates.First(candidate => IsBefore(candidate, EntityOfLayer2)));
        Release();
        Assert.Equal(block.Take(2), ItemsOfLayer(1).Take(2));
    }

    [AvaloniaFact]
    public void Confirm_AGrabOfABlock_MovesTheBlockAsOneUndoStep()
    {
        var block = SelectThreeEntities();

        view.Grab.Start(Tree.Selection.SelectedNode!);
        var grabbed = view.Grab.Drag!;
        Assert.True(grabbed.Nodes.IsBlock);
        var target = grabbed.Candidates.First(candidate => IsBefore(candidate, EntityOfLayer2));
        for (var step = 0; step < grabbed.Candidates.Count && !ReferenceEquals(grabbed.Look?.Candidate, target); step++)
            view.Grab.StepDown();
        view.Grab.Confirm();
        window.Settle();

        Assert.Equal(block.Append(ItemsOfLayer(1)[3]), ItemsOfLayer(1));
        Assert.Same(block[1], Tree.Selection.SelectedNode!.Item);
        scene.Undo.Undo();
        Assert.Equal(4, ItemsOfLayer(0).Count);
        Assert.False(scene.Undo.CanUndo);
    }
}
