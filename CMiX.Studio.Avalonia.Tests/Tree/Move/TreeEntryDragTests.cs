// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drag;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Move;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Move
{
    // The pointer drag of an entry of the tree: the start, the pick, the cancel and the drop. The points are in the panel of the entries.
    public class TreeEntryDragTests : IDisposable
    {
        private const double PressX = 120;
        private const double PixelsPerLevel = 24;

        private readonly Scene scene;
        private readonly Window window;
        private readonly PanelProjectTree view;

        private double pressY;
        private Point last;

        // Layer 1 of A has two entities, a filter and modifiers. Layer 2 of A is empty. Every card with entries is open.
        public TreeEntryDragTests()
        {
            scene = CreateScene([2, 1], s => AddKinds(s.Layer));
            TestServiceProviderFactory.ExpandAll(scene.Tree);
            var screen = TreeTestScreen.Show(scene.Tree, 400, 900);
            view = screen.View;
            window = screen.Window;
        }

        public void Dispose() => window.Close();

        private PanelTreeEntries Panel => view.Entries;

        private TreeDrag Drag => Assert.IsType<TreeDrag>(view.EntryDrag.Drag);

        private TreeCandidate Picked => Drag.Look!.Candidate;

        private TreeNode Entity(int index) => scene.Group<EntitiesGroup>(0).Children[index];

        private TreeNode Modifier(int index) => scene.Group<ModifiersGroup>(0).Children[index];

        private Point InWindow(double x, double y) => Panel.TranslatePoint(new Point(x, y), window)!.Value;

        private void Press(TreeNode node)
        {
            TreeDragMouse.Render(window);
            pressY = Panel.Layout.PlaceOf(TreeKeys.Of(node))!.Y + 16;
            window.MouseDown(InWindow(PressX, pressY), MouseButton.Left);
        }

        private void MoveTo(double x, double y)
        {
            last = InWindow(x, y);
            TreeDragMouse.MoveTo(window, last);
        }

        private void Start(TreeNode node)
        {
            Press(node);
            MoveTo(PressX, pressY + 8);
        }

        // The point where the candidate is at the distance zero.
        private double XOf(int depth) => PressX + (depth - Drag.Press.Depth) * PixelsPerLevel;

        private double YOf(TreeCandidate candidate) => candidate.Place.Y + Drag.Press.GrabOffsetY;

        private void MoveTo(TreeCandidate candidate) => MoveTo(XOf(candidate.Place.Depth), YOf(candidate));

        private void Release() => TreeDragMouse.Release(window, last);

        private TreeCandidate InsideOf(TreeNode card) =>
            Drag.Candidates.First(candidate => candidate.Slot.Position == DropPosition.Inside && ReferenceEquals(candidate.Slot.ShownTarget.Model, card.Item));

        private void AssertEntriesAt(TreeLayout layout) =>
            Assert.All(layout.Places, place => Assert.Equal(place.Y, PanelTreeEntries.GetTop(Assert.IsType<EntryTree>(Panel.EntryOf(place.Key)))));

        [AvaloniaFact]
        public void Move_PastTheThreshold_StartsTheDragAndShowsTheDraggedEntry()
        {
            Start(Entity(0));

            Assert.True(scene.Tree.IsDragging);
            Assert.Contains(EntryTree.DraggedClass, Panel.EntryOf(Drag.Look!.Dragged)!.Classes);
            Assert.True(view.DragNote.IsVisible);
        }

        [AvaloniaFact]
        public void Drag_DuringASearch_DoesNotStart()
        {
            scene.Tree.SearchText = Entity(0).Header;
            TreeDragMouse.Render(window);

            Start(Entity(0));

            Assert.False(view.EntryDrag.IsDragging);
            Assert.False(scene.Tree.IsDragging);
        }

        [AvaloniaFact]
        public void Move_InsideTheThreshold_StartsNoDrag()
        {
            Press(Entity(0));
            MoveTo(PressX + 2, pressY + 2);

            Assert.False(view.EntryDrag.IsDragging);
            Assert.False(scene.Tree.IsDragging);
        }

        [AvaloniaFact]
        public void Move_OverACandidate_PutsTheEntriesAtTheirPlacesInItAndNamesTheTarget()
        {
            Start(Entity(0));
            var target = InsideOf(scene.LayerNodeOfA(1));

            MoveTo(target);

            Assert.Same(target, Picked);
            AssertEntriesAt(target.Layout);
            Assert.Equal($"Move into {scene.LayerNodeOfA(1).Header}. Grey entries can not take it.", view.DragNote.Text);
        }

        [AvaloniaFact]
        public void Move_ToTheXOfALevel_PicksACandidateAtThatDepth()
        {
            Start(Modifier(0));
            var pair = Drag.Candidates.SelectMany(a => Drag.Candidates.Where(b => b.Place.Depth > a.Place.Depth), (a, b) => new { A = a, B = b })
                .MinBy(pair => Math.Abs(pair.A.Place.Y - pair.B.Place.Y))!;
            var y = (YOf(pair.A) + YOf(pair.B)) / 2;

            MoveTo(XOf(pair.A.Place.Depth), y);
            var shallow = Picked.Place.Depth;
            MoveTo(XOf(pair.B.Place.Depth), y);

            Assert.Equal(pair.A.Place.Depth, shallow);
            Assert.Equal(pair.B.Place.Depth, Picked.Place.Depth);
        }

        [AvaloniaFact]
        public void Move_LessThanTheHysteresisTowardAnotherCandidate_KeepsTheCurrent()
        {
            Start(Entity(0));
            var current = InsideOf(scene.LayerNodeOfA(1));
            var next = Drag.Candidates.Where(candidate => candidate.Place.Depth == current.Place.Depth && candidate.Place.Y != current.Place.Y)
                .MinBy(candidate => Math.Abs(candidate.Place.Y - current.Place.Y))!;
            var half = (next.Place.Y - current.Place.Y) / 2;
            var toward = Math.Sign(half);
            MoveTo(current);

            MoveTo(XOf(current.Place.Depth), YOf(current) + half + toward * 2);
            var kept = Picked.Place.Y;
            MoveTo(XOf(current.Place.Depth), YOf(current) + half + toward * 4);

            Assert.Equal(current.Place.Y, kept);
            Assert.Equal(next.Place.Y, Picked.Place.Y);
        }

        [AvaloniaFact]
        public void Move_OverTheEntries_ShowsNoHoverAndNoSelection()
        {
            Start(Entity(0));

            MoveTo(PressX, Panel.Layout.PlaceOf(TreeKeys.Of(scene.Group<ModifiersGroup>(0)))!.Y + 16);

            Assert.DoesNotContain(Panel.RealizedEntries, entry => entry.IsPointerOver);
            Assert.NotNull(scene.Tree.SelectedNode);
            Assert.DoesNotContain(Panel.RealizedEntries, entry => entry.IsSelected);
        }

        [AvaloniaFact]
        public void Escape_DuringADrag_PutsEveryEntryBackAndMovesNothing()
        {
            var before = Panel.Layout;
            Start(Entity(0));
            MoveTo(InsideOf(scene.LayerNodeOfA(1)));

            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            TreeTestScreen.Settle(window);

            Assert.False(scene.Tree.IsDragging);
            Assert.False(view.DragNote.IsVisible);
            AssertEntriesAt(before);
            Assert.Equal(2, scene.Layer.ModelEntityManager.ManagerData.Items.Count);
        }

        [AvaloniaFact]
        public void RightPress_DuringADrag_CancelsItMovesNothingAndOpensNoMenu()
        {
            var before = Panel.Layout;
            Start(Entity(0));
            MoveTo(InsideOf(scene.LayerNodeOfA(1)));

            window.MouseDown(last, MouseButton.Right);
            window.MouseUp(last, MouseButton.Right);
            TreeTestScreen.Settle(window);

            Assert.False(view.EntryDrag.IsDragging);
            Assert.False(scene.Tree.IsDragging);
            Assert.False(view.DragNote.IsVisible);
            Assert.DoesNotContain(PanelProjectTree.DraggingClass, view.Classes);
            AssertEntriesAt(before);
            Assert.Equal(2, scene.Layer.ModelEntityManager.ManagerData.Items.Count);
            Assert.NotEqual(true, view.Menu?.IsOpen);
        }

        [AvaloniaFact]
        public void RightClick_OnAnEntryAfterADragEndedByARightPress_OpensTheMenuOfTheEntry()
        {
            Start(Entity(0));
            window.MouseDown(last, MouseButton.Right);
            window.MouseUp(last, MouseButton.Right);
            Release();
            TreeTestScreen.Settle(window);

            window.RightClick(InWindow(PressX, Panel.Layout.PlaceOf(TreeKeys.Of(Entity(1)))!.Y + 16));

            Assert.True(view.Menu?.IsOpen);
        }

        // The other entity is a bright entry: it is neither dimmed nor dragged.
        [AvaloniaFact]
        public void CursorFrame_DuringAnEntryDrag_Hides()
        {
            Start(Entity(0));
            scene.Tree.CursorNode = Entity(1);
            TreeDragMouse.Render(window);
            var bright = Assert.IsType<EntryTree>(Panel.EntryOf(Entity(1)));

            Assert.Contains(PanelProjectTree.DraggingClass, view.Classes);
            Assert.Contains("cursor", bright.Classes);
            Assert.DoesNotContain(EntryTree.DimmedClass, bright.Classes);
            Assert.DoesNotContain(EntryTree.DraggedClass, bright.Classes);
            Assert.False(TreeLook.Named(bright, "cursorFrame").IsEffectivelyVisible);
        }

        [AvaloniaFact]
        public void Escape_DuringADrag_ClearsTheDraggingClassAndShowsTheCursorFrame()
        {
            Start(Entity(0));
            scene.Tree.CursorNode = Entity(1);

            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            TreeTestScreen.Settle(window);

            Assert.DoesNotContain(PanelProjectTree.DraggingClass, view.Classes);
            Assert.True(TreeLook.Named(Assert.IsType<EntryTree>(Panel.EntryOf(Entity(1))), "cursorFrame").IsEffectivelyVisible);
        }

        [AvaloniaFact]
        public void Release_OnACandidate_MovesTheItemSelectsItAndMakesOneUndoStep()
        {
            var entity = Entity(0).Item!;
            Start(Entity(0));
            MoveTo(InsideOf(scene.LayerNodeOfA(1)));

            Release();
            TreeTestScreen.Settle(window);

            Assert.False(scene.Tree.IsDragging);
            Assert.Contains(entity, scene.LayerOfA(1).ModelEntityManager.ManagerData.Items);
            Assert.Same(entity, scene.Tree.SelectedNode?.Item);
            AssertEntriesAt(Panel.Layout);

            scene.Undo.Undo();

            Assert.Contains(entity, scene.Layer.ModelEntityManager.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Release_AtTheOwnPlace_MovesNothing()
        {
            var entities = scene.Layer.ModelEntityManager.ManagerData.Items.ToArray();
            Start(Entity(0));

            Release();

            Assert.False(scene.Tree.IsDragging);
            Assert.Equal(entities, scene.Layer.ModelEntityManager.ManagerData.Items);
        }

        [AvaloniaFact]
        public void CancelDrag_OfTheTree_EndsTheDragOfTheView()
        {
            Start(Entity(0));

            scene.Tree.Views.CancelDrag();

            Assert.False(view.EntryDrag.IsDragging);
            Assert.False(scene.Tree.IsDragging);
        }

        [AvaloniaFact]
        public void CaptureLost_DuringADrag_CancelsTheDrag()
        {
            IPointer? pointer = null;
            window.AddHandler(InputElement.PointerMovedEvent, (_, e) => pointer = e.Pointer, handledEventsToo: true);
            Start(Entity(0));

            pointer!.Capture(null);

            Assert.False(view.EntryDrag.IsDragging);
            Assert.False(scene.Tree.IsDragging);
        }

        [AvaloniaTheory]
        [InlineData(RawInputModifiers.Control)]
        [InlineData(RawInputModifiers.Shift)]
        public void Press_WithCtrlOrShiftThenMove_StartsNoDrag(RawInputModifiers modifiers)
        {
            TreeDragMouse.Render(window);
            pressY = Panel.Layout.PlaceOf(TreeKeys.Of(Entity(0)))!.Y + 16;
            window.MouseDown(InWindow(PressX, pressY), MouseButton.Left, modifiers);

            MoveTo(PressX, pressY + 8);

            Assert.False(view.EntryDrag.IsDragging);
        }

        [AvaloniaFact]
        public void Press_OnTheEmptyAreaOfACardThenMovePastTheThreshold_StartsADragAndKeepsTheCardAsItIs()
        {
            TreeDragMouse.Render(window);
            var layer = scene.LayerNodeOfA(0);
            var entry = Assert.IsType<EntryTree>(Panel.EntryOf(layer));
            var blank = entry.TranslatePoint(new Point(entry.Bounds.Width - 100, entry.Bounds.Height / 2), window)!.Value;
            var before = layer.IsExpanded;
            window.MouseDown(blank, MouseButton.Left);

            TreeDragMouse.MoveTo(window, new Point(blank.X, blank.Y + 2));
            Assert.False(view.EntryDrag.IsDragging);
            TreeDragMouse.MoveTo(window, new Point(blank.X, blank.Y + 8));

            Assert.True(view.EntryDrag.IsDragging);
            window.Press(PhysicalKey.Escape);
            window.MouseUp(new Point(blank.X, blank.Y + 8), MouseButton.Left);
            window.Settle();
            Assert.Equal(before, layer.IsExpanded);
        }

        [AvaloniaFact]
        public void Press_OnTheTriangleOfACardThenMovePastTheThreshold_StartsNoDrag()
        {
            TreeDragMouse.Render(window);
            var entry = Assert.IsType<EntryTree>(Panel.EntryOf(scene.LayerNodeOfA(0)));

            AssertNoDragFrom(window.CenterOf(entry.ChevronHit));
        }

        [AvaloniaFact]
        public void Press_OnTheKindIconOfACardThenMovePastTheThreshold_StartsNoDrag()
        {
            TreeDragMouse.Render(window);
            var entry = Assert.IsType<EntryTree>(Panel.EntryOf(scene.LayerNodeOfA(0)));

            AssertNoDragFrom(window.CenterOf(entry.IconHit));
        }

        [AvaloniaFact]
        public void Press_OnTheNameOfACardThenMovePastTheThreshold_StartsADrag()
        {
            TreeDragMouse.Render(window);
            var entry = Assert.IsType<EntryTree>(Panel.EntryOf(scene.LayerNodeOfA(0)));
            var name = entry.NameText.TranslatePoint(new Point(10, entry.NameText.Bounds.Height / 2), window)!.Value;
            window.MouseDown(name, MouseButton.Left);

            TreeDragMouse.MoveTo(window, new Point(name.X, name.Y + 8));

            Assert.True(view.EntryDrag.IsDragging);
            window.Press(PhysicalKey.Escape);
            window.MouseUp(new Point(name.X, name.Y + 8), MouseButton.Left);
        }

        private void AssertNoDragFrom(Point press)
        {
            scene.ClearUndo();
            window.MouseDown(press, MouseButton.Left);

            TreeDragMouse.MoveTo(window, new Point(press.X, press.Y + 40));
            window.MouseUp(new Point(press.X, press.Y + 40), MouseButton.Left);
            window.Settle();

            Assert.False(view.EntryDrag.IsDragging);
            Assert.False(scene.Tree.IsDragging);
            Assert.False(scene.Undo.CanUndo);
        }

        [AvaloniaFact]
        public void Press_WithCtrlOnTheIconOfACardThenMove_StartsNoDrag()
        {
            TreeDragMouse.Render(window);
            var entry = Assert.IsType<EntryTree>(Panel.EntryOf(scene.LayerNodeOfA(0)));
            var icon = entry.IconHit.TranslatePoint(new Point(entry.IconHit.Bounds.Width / 2, entry.IconHit.Bounds.Height / 2), window)!.Value;
            window.MouseDown(icon, MouseButton.Left, RawInputModifiers.Control);

            TreeDragMouse.MoveTo(window, new Point(icon.X, icon.Y + 8));

            Assert.False(view.EntryDrag.IsDragging);
        }
    }
}
