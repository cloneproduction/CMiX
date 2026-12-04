// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.ViewModels.Tree.Drop;
using CMiX.Studio.Avalonia.ViewModels.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Layer = CMiX.Core.Compositing.Layer;
using static CMiX.Studio.Avalonia.Tests.Support.TreeTestScreen;

namespace CMiX.Studio.Avalonia.Tests.Tree.Move
{
    // Tree.Grab (G) steps through the candidates of the pointer drag with the arrow keys and drops with Enter.
    public class TreeGrabTests : IDisposable
    {
        private readonly TestWindows windows = new();
        private PanelProjectTree? view;

        public void Dispose()
        {
            windows.Dispose();
            view = null;
        }

        private sealed record Scene : TreeMainScreen
        {
            public Scene(TreeMainScreen shown) : base(shown) { }

            public Layer[] Layers => Enumerable.Range(0, 3).Select(Layer).ToArray();
            public int UndoSteps => UndoCounts.StepsOf(Undo);
        }

        // The order of the layers after the keys, as the original indices of the layers.
        private sealed record Outcome(int[] Order, int UndoSteps);

        // One composition with three empty layers, in the tree of the left panel. The layer rows are closed. The composition is selected.
        private Scene Show()
        {
            var screen = new Scene(TreeMainScreen.Show(windows, panel: PanelChoice.Tree));
            foreach (var panelCollapse in screen.Window.GetVisualDescendants().OfType<CMiX.UI.Panels.PanelCollapse>())
                panelCollapse.Duration = TimeSpan.Zero;
            for (var i = 0; i < 3; i++)
                screen.LayerNode(i).IsExpanded = false;
            screen.Tree.SelectedNode = screen.CompositionNode;
            Settle(screen.Window);
            screen.Undo.Clear();
            return screen;
        }

        private Scene ShowNewTree()
        {
            var screen = Show();
            view = screen.View;
            Settle(screen.Window);
            return screen;
        }

        private PanelProjectTree View => view!;

        private static void Press(Scene screen, string keys)
        {
            foreach (var key in keys.Split(' '))
                screen.Window.Press(key == "Down" ? PhysicalKey.ArrowDown : key == "Up" ? PhysicalKey.ArrowUp : PhysicalKey.Enter);
        }

        // The middle of the row of the node in the tree, in the window.
        private Point On(Scene screen, TreeNode node)
        {
            TreeDragMouse.Render(screen.Window);
            var row = View.Rows.RowOf(node)!;
            return row.TranslatePoint(new Point(row.Bounds.Width / 2, row.Bounds.Height / 2), screen.Window)!.Value;
        }

        // The pointer rests on the composition row first, so the grab starts at a known place.
        private void GrabFirstLayer(Scene screen)
        {
            screen.Window.MouseMove(On(screen, screen.CompositionNode));
            screen.Tree.CursorNode = screen.LayerNode(0);
            Settle(screen.Window);
            View.Rows.RowOf(screen.LayerNode(0))!.Focus();
            Settle(screen.Window);
            screen.Window.Press(PhysicalKey.G);
            Assert.True(View.Grab.IsGrabbing);
        }

        private Outcome NewGrab(string keys)
        {
            var screen = ShowNewTree();
            var before = screen.Layers;
            GrabFirstLayer(screen);

            Press(screen, keys);

            return OutcomeOf(screen, before);
        }

        private static Outcome OutcomeOf(Scene screen, Layer[] before) =>
            new(screen.Layers.Select(layer => Array.IndexOf(before, layer)).ToArray(), screen.UndoSteps);

        // The own place of the layer and the places that leave it where it is are no candidates. The candidates are the start, the place before the last layer and the end.
        [AvaloniaTheory]
        [InlineData("Down Enter", new[] { 1, 0, 2 }, 1)]
        [InlineData("Down Down Enter", new[] { 1, 2, 0 }, 1)]
        [InlineData("Down Down Down Enter", new[] { 1, 2, 0 }, 1)]
        [InlineData("Down Down Down Up Enter", new[] { 1, 0, 2 }, 1)]
        [InlineData("Down Down Down Down Down Enter", new[] { 1, 2, 0 }, 1)]
        [InlineData("Up Enter", new[] { 0, 1, 2 }, 0)]
        public void Enter_AfterTheKeys_GivesTheLayerOrderOfTheShownPlace(string keys, int[] order, int undoSteps)
        {
            var outcome = NewGrab(keys);

            Assert.Equal(order, outcome.Order);
            Assert.Equal(undoSteps, outcome.UndoSteps);
        }

        [AvaloniaFact]
        public void G_OnALayer_StartsTheGrabWithTheFrameTheGrabHintsAndTheRowAtItsPlace()
        {
            var screen = ShowNewTree();

            GrabFirstLayer(screen);

            Assert.True(screen.Tree.IsDragging);
            Assert.True(View.Classes.Contains(TreeGrab.GrabbingClass));
            Assert.True(View.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "grabFrame").IsEffectivelyVisible);
            Assert.Equal(TreeHintMode.Grab, View.HintMode);
            Assert.True(View.Grab.Drag!.IsAtItsOwnPlace());
            Assert.Contains(RowTree.DraggedClass, View.Rows.RowOf(screen.LayerNode(0))!.Classes);
        }

        [AvaloniaFact]
        public void CursorFrame_DuringAGrab_Hides()
        {
            var screen = ShowNewTree();

            GrabFirstLayer(screen);
            Settle(screen.Window);

            Assert.Contains(PanelProjectTree.DraggingClass, View.Classes);
            Assert.Contains("cursor", View.Rows.RowOf(screen.LayerNode(0))!.Classes);
            Assert.False(View.Rows.RowOf(screen.LayerNode(0))!.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "cursorFrame").IsEffectivelyVisible);
        }

        [AvaloniaFact]
        public void Grab_DuringASearch_DoesNotStart()
        {
            var screen = ShowNewTree();
            screen.Tree.SearchText = "Layer";
            Settle(screen.Window);

            screen.Tree.CursorNode = screen.LayerNode(0);
            View.Grab.Start(screen.LayerNode(0));

            Assert.False(View.Grab.IsGrabbing);
            Assert.False(screen.Tree.IsDragging);
        }

        [AvaloniaFact]
        public void Grab_DuringASearch_CannotRunTheGrabCommand()
        {
            var screen = ShowNewTree();
            screen.Window.MouseMove(On(screen, screen.CompositionNode));
            screen.Tree.CursorNode = screen.LayerNode(0);
            View.Rows.RowOf(screen.LayerNode(0))!.Focus();
            Settle(screen.Window);
            Assert.True(screen.Tree.GrabTargetCommand.CanExecute(null));

            screen.Tree.SearchText = "Layer";
            Settle(screen.Window);

            Assert.False(screen.Tree.GrabTargetCommand.CanExecute(null));
        }

        [AvaloniaFact]
        public void Escape_DuringTheGrab_EndsItAndMovesNothing()
        {
            var screen = ShowNewTree();
            var before = screen.Layers;
            GrabFirstLayer(screen);
            screen.Window.Press(PhysicalKey.ArrowDown);

            screen.Window.Press(PhysicalKey.Escape);

            Assert.False(View.Grab.IsGrabbing);
            Assert.False(screen.Tree.IsDragging);
            Assert.Equal(before, screen.Layers);
            Assert.Equal(0, screen.UndoSteps);
            Assert.False(View.Classes.Contains(TreeGrab.GrabbingClass));
            Assert.False(View.Classes.Contains(PanelProjectTree.DraggingClass));
            Assert.Equal(TreeHintMode.Idle, View.HintMode);
            Assert.DoesNotContain(View.Rows.RealizedRows, row => row.Classes.Contains(RowTree.DraggedClass));
        }

        [AvaloniaFact]
        public void ContentRemoved_DuringTheGrab_EndsTheGrabWithNoException()
        {
            var screen = ShowNewTree();
            GrabFirstLayer(screen);

            ((ContentControl)View.Parent!).Content = null;
            Settle(screen.Window);

            Assert.False(screen.Tree.IsDragging);
        }

        [AvaloniaFact]
        public void Down_DuringTheGrab_ShowsTheNextCandidateInTreeOrder()
        {
            var screen = ShowNewTree();
            GrabFirstLayer(screen);
            var drag = View.Grab.Drag!;
            var start = drag.Candidates.ToList().FindIndex(candidate => ReferenceEquals(candidate.Slot.Target, screen.LayerNode(0)));

            screen.Window.Press(PhysicalKey.ArrowDown);

            Assert.Equal(drag.Candidates[start + 1].Slot, drag.Look!.Candidate.Slot);
            Assert.Equal(drag.Candidates[start + 1].Place.Y, PanelTreeRows.GetTop(View.Rows.RowOf(screen.LayerNode(0))!));
        }

        [AvaloniaFact]
        public void Enter_AfterDown_DropsTheLayerAsOneUndoStepAndSelectsIt()
        {
            var screen = ShowNewTree();
            var before = screen.Layers;
            var grabbed = screen.LayerNode(0).Item;
            GrabFirstLayer(screen);
            screen.Window.Press(PhysicalKey.ArrowDown);
            screen.Window.Press(PhysicalKey.ArrowDown);

            screen.Window.Press(PhysicalKey.Enter);

            Assert.False(View.Grab.IsGrabbing);
            Assert.NotEqual(before, screen.Layers);
            Assert.Equal(1, screen.UndoSteps);
            Assert.Same(grabbed, screen.Tree.SelectedNode!.Item);
            screen.Undo.Undo();
            Assert.Equal(before, screen.Layers);
        }

        [AvaloniaFact]
        public void Enter_AtTheStartPlace_EndsTheGrabWithNoMove()
        {
            var screen = ShowNewTree();
            var before = screen.Layers;
            GrabFirstLayer(screen);

            screen.Window.Press(PhysicalKey.Enter);

            Assert.False(View.Grab.IsGrabbing);
            Assert.Equal(before, screen.Layers);
            Assert.Equal(0, screen.UndoSteps);
            Assert.Same(screen.CompositionNode, screen.Tree.SelectedNode);
        }

        [AvaloniaFact]
        public void Click_AfterALongMoveOfThePointer_PutsTheLayerAtThePlaceUnderThePointer()
        {
            var screen = ShowNewTree();
            var before = screen.Layers;
            GrabFirstLayer(screen);
            var target = On(screen, screen.LayerNode(2));

            screen.Window.MouseMove(target);
            Settle(screen.Window);
            Assert.Equal(3, View.Grab.Drag!.Look!.Candidate.Slot.ListPlace.Index);
            screen.Window.MouseDown(target, MouseButton.Left);
            screen.Window.MouseUp(target, MouseButton.Left);
            Settle(screen.Window);

            Assert.False(View.Grab.IsGrabbing);
            Assert.False(View.RowDrag.IsDragging);
            Assert.Equal(new[] { before[1], before[2], before[0] }, screen.Layers);
            Assert.Equal(1, screen.UndoSteps);
        }

        [AvaloniaFact]
        public void ASmallMoveOfThePointer_AfterAKey_KeepsTheMarkOfTheKey()
        {
            var screen = ShowNewTree();
            GrabFirstLayer(screen);
            screen.Window.Press(PhysicalKey.ArrowDown);
            var marked = View.Grab.Drag!.Look!.Candidate.Slot;
            var start = On(screen, screen.CompositionNode);

            screen.Window.MouseMove(start + new Vector(0, TreeGrab.MouseTakeOver / 2));
            Settle(screen.Window);

            Assert.Equal(marked, View.Grab.Drag!.Look!.Candidate.Slot);
        }

        [AvaloniaFact]
        public void RightClick_DuringTheGrab_EndsItAndOpensNoMenu()
        {
            var screen = ShowNewTree();
            var before = screen.Layers;
            GrabFirstLayer(screen);
            var point = On(screen, screen.LayerNode(2));

            screen.Window.MouseDown(point, MouseButton.Right);
            screen.Window.MouseUp(point, MouseButton.Right);
            Settle(screen.Window);

            Assert.False(View.Grab.IsGrabbing);
            Assert.Equal(before, screen.Layers);
            Assert.NotEqual(true, View.Menu?.IsOpen);
        }

        // A point of the window to the right of the tree, with a menu on the window.
        private Point OutsideTheTree(Scene screen)
        {
            screen.Window.ContextMenu = new ContextMenu { Items = { new MenuItem { Header = "Outside" } } };
            var right = View.TranslatePoint(new Point(View.Bounds.Width, View.Bounds.Height / 2), screen.Window)!.Value;
            return right + new Vector(40, 0);
        }

        [AvaloniaFact]
        public void RightClick_OutsideTheTreeDuringTheGrab_EndsItAndOpensNoMenu()
        {
            var screen = ShowNewTree();
            var before = screen.Layers;
            GrabFirstLayer(screen);
            var outside = OutsideTheTree(screen);

            screen.Window.RightClick(outside);

            Assert.False(View.Grab.IsGrabbing);
            Assert.Equal(before, screen.Layers);
            var areas = screen.Window.FindControl<CMiX.UI.Areas.PanelAreas>("panelAreas")!;
            var host = areas.HostOf(areas.AreaUnderPointer!)!;
            Assert.Null(areas.OpenMenuOf(host));
            Assert.False(screen.Window.ContextMenu!.IsOpen);
            screen.Window.RightClick(outside);
            Assert.True(areas.OpenMenuOf(host)!.IsOpen);
        }

        [AvaloniaFact]
        public void RightClick_OnARowAfterAGrabEndedOutside_OpensTheMenuOfTheRow()
        {
            var screen = ShowNewTree();
            GrabFirstLayer(screen);
            screen.Window.RightClick(OutsideTheTree(screen));
            screen.Window.ContextMenu = null;

            screen.Window.RightClick(On(screen, screen.LayerNode(2)));

            Assert.True(View.Menu?.IsOpen);
        }

        [AvaloniaFact]
        public void Click_DuringTheGrab_DropsAndDoesNotSelectTheRowUnderThePointer()
        {
            var screen = ShowNewTree();
            var grabbed = screen.LayerNode(0).Item;
            var under = screen.LayerNode(2).Item;
            GrabFirstLayer(screen);
            var target = On(screen, screen.LayerNode(2));
            screen.Window.MouseMove(target);
            Settle(screen.Window);

            screen.Window.MouseDown(target, MouseButton.Left);
            screen.Window.MouseUp(target, MouseButton.Left);
            Settle(screen.Window);

            Assert.False(View.Grab.IsGrabbing);
            Assert.Equal(1, screen.UndoSteps);
            Assert.Same(grabbed, screen.Tree.SelectedNode!.Item);
            Assert.DoesNotContain(screen.Tree.SelectedNodes, node => ReferenceEquals(node.Item, under));
        }

        [AvaloniaFact]
        public void ContextRequested_DuringTheGrab_OpensNoMenuAndTheGrabGoesOn()
        {
            var screen = ShowNewTree();
            GrabFirstLayer(screen);
            var row = View.Rows.RowOf(screen.LayerNode(2))!;
            var request = new ContextRequestedEventArgs { Source = row };

            row.RaiseEvent(request);
            Settle(screen.Window);

            Assert.True(request.Handled);
            Assert.NotEqual(true, View.Menu?.IsOpen);
            Assert.True(View.Grab.IsGrabbing);
        }
    }
}
