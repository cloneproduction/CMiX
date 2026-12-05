// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Menus;
using CMiX.UI.Popups;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Placement;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeTestScreen;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Tree.Views
{
    // The menus of the tree: a key opens at the cursor row, a right click at the pointer. The kind of a row gives its menu.
    public class TreeMenusTests : IDisposable
    {
        private sealed record Scene : TreeMainScreen
        {
            public Scene(TreeMainScreen shown) : base(shown) { }

            public ContextMenu? Menu => View.Menu;
            public RowTree RowOf(TreeNode node) => Assert.IsType<RowTree>(View.Rows.RowOf(node));
        }

        private Scene? screen;
        private readonly TestWindows windows = new();

        public void Dispose()
        {
            if (screen == null)
                return;

            screen.Menu?.Close();
            screen.View.MenuAddPanel.Close();
            windows.Dispose();
            Dispatcher.UIThread.RunJobs();
        }

        // One composition with three layers. The first layer is selected. The focus is on its row.
        private Scene Show()
        {
            screen = new Scene(TreeMainScreen.Show(windows, panel: PanelChoice.Tree));
            screen.Tree.SelectedNode = screen.LayerNode(0);
            Settle(screen.Window);
            screen.RowOf(screen.LayerNode(0)).Focus();
            Settle(screen.Window);
            return screen;
        }

        // Down moves the cursor away from the selected row. The pointer rests on the last layer, away from the cursor row.
        private static TreeNode MoveCursorDown(Scene screen)
        {
            screen.Window.MouseMove(screen.Window.CenterOf(screen.RowOf(screen.LayerNode(2))));
            screen.Window.Press(PhysicalKey.ArrowDown);
            var cursor = screen.Tree.CursorNode!;
            Assert.NotSame(screen.Tree.SelectedNode, cursor);
            Assert.NotSame(screen.LayerNode(2), cursor);
            return cursor;
        }

        // The visible panel of the menu, without the margin of the shadow.
        private static Rect MenuBox(Scene screen)
        {
            var frame = screen.Menu!.GetVisualDescendants().OfType<PopupFrame>().First();
            var origin = frame.TranslatePoint(default, screen.Window)!.Value;
            return new Rect(origin.X + PopupFrame.ShadowMargin.Left, origin.Y + PopupFrame.ShadowMargin.Top,
                frame.Bounds.Width - PopupFrame.ShadowMargin.Left - PopupFrame.ShadowMargin.Right,
                frame.Bounds.Height - PopupFrame.ShadowMargin.Top - PopupFrame.ShadowMargin.Bottom);
        }

        private static string? MenuTitle(Scene screen) => PopupTitle.GetText(screen.Menu!);

        // A key opens the menu under the cursor: the anchor row of the menu is on the middle of the tree row.
        private static void AssertMenuOnRow(Scene screen, TreeNode node)
        {
            Assert.True(screen.Menu?.IsOpen);
            Assert.Equal(node.Header, MenuTitle(screen));
            var middle = TreeRowAnchor.CenterOf(screen.RowOf(node), screen.Window)!.Value;
            var anchor = screen.Menu!.Items.OfType<MenuItem>().Single(MenuAnchor.GetIsAnchor);
            var anchorMiddle = anchor.TranslatePoint(new Point(anchor.Bounds.Width / 2, anchor.Bounds.Height / 2), screen.Window)!.Value;
            Assert.Equal(middle.Y, anchorMiddle.Y, 0.51);
            Assert.True(MenuBox(screen).Contains(middle));
        }

        // The pointer on the middle of the tree, under the rows.
        private static Point PointOnTree(Scene screen)
        {
            var view = screen.View;
            var point = view.TranslatePoint(new Point(view.Bounds.Width / 2, view.Bounds.Height / 2), screen.Window)!.Value;
            screen.Window.MouseMove(point);
            Settle(screen.Window);
            Assert.True(view.IsPointerOver);
            return point;
        }

        private static void PointBesideTree(Scene screen)
        {
            var view = screen.View;
            var right = view.TranslatePoint(new Point(view.Bounds.Width, 0), screen.Window)!.Value.X;
            screen.Window.MouseMove(new Point(right + 10, 10));
            Settle(screen.Window);
            Assert.False(view.IsPointerOver);
        }

        private static Control AddRow(Scene screen, string text)
        {
            var list = screen.View.MenuAddPanel.List;
            return list.RowVisuals[list.VisibleTexts.ToList().IndexOf(text)];
        }

        private static Point SearchFieldMiddle(Scene screen)
        {
            var search = screen.View.MenuAddPanel.List.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "PART_Search");
            return screen.Window.CenterOf(search);
        }

        // The anchor row of the menu is on the point, and the point is inside the menu.
        private static void AssertMenuOnPoint(Scene screen, TreeNode node, Point point)
        {
            Assert.True(screen.Menu?.IsOpen);
            Assert.Equal(node.Header, MenuTitle(screen));
            var anchor = screen.Menu!.Items.OfType<MenuItem>().Single(MenuAnchor.GetIsAnchor);
            var anchorMiddle = anchor.TranslatePoint(new Point(anchor.Bounds.Width / 2, anchor.Bounds.Height / 2), screen.Window)!.Value;
            Assert.Equal(point.Y, anchorMiddle.Y, 0.51);
            Assert.True(MenuBox(screen).Contains(point));
        }

        [AvaloniaFact]
        public void ShiftA_PointerOverTheTree_PutsTheSearchFieldOnThePointer()
        {
            var screen = Show();
            var pointer = PointOnTree(screen);

            screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
            Settle(screen.Window);

            Assert.True(screen.View.MenuAddPanel.IsOpen);
            var field = SearchFieldMiddle(screen);
            Assert.Equal(pointer.X, field.X, 1.5);
            Assert.Equal(pointer.Y, field.Y, 1.5);
        }

        // The + of the toolbar opens the panel with no search field, then closes it.
        private static void OpenAndCloseThePanelOfThePlus(Scene screen)
        {
            var plus = screen.View.GetVisualDescendants().OfType<Button>().First(button => button.Name == "addButton");
            screen.Window.Click(plus);
            Settle(screen.Window);
            Assert.False(screen.View.MenuAddPanel.List.ShowsSearch);

            screen.View.MenuAddPanel.Close();
            Settle(screen.Window);
            screen.RowOf(screen.LayerNode(0)).Focus();
            Settle(screen.Window);
        }

        // The search field shows and is the first part of the list.
        private static void AssertSearchFieldAtTheTop(Scene screen)
        {
            var list = screen.View.MenuAddPanel.List;
            var search = list.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "PART_Search");
            Assert.True(screen.View.MenuAddPanel.IsOpen);
            Assert.True(search.IsEffectivelyVisible);
            Assert.Equal(list.TranslatePoint(default, screen.Window)!.Value.Y, search.TranslatePoint(default, screen.Window)!.Value.Y, 0.51);
        }

        [AvaloniaFact]
        public void ShiftA_AfterThePanelOfThePlus_ShowsTheSearchFieldAtTheTop()
        {
            var screen = Show();
            OpenAndCloseThePanelOfThePlus(screen);
            PointOnTree(screen);

            screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
            Settle(screen.Window);

            AssertSearchFieldAtTheTop(screen);
        }

        [AvaloniaFact]
        public void Click_TheAddRowOfTheMenuAfterThePanelOfThePlus_ShowsTheSearchFieldAtTheTop()
        {
            var screen = Show();
            OpenAndCloseThePanelOfThePlus(screen);

            OpenAddPanelOfMenu(screen);

            AssertSearchFieldAtTheTop(screen);
        }

        [AvaloniaFact]
        public void ShiftA_AfterAPick_PutsThePickedRowOnThePointer()
        {
            var screen = Show();
            PointOnTree(screen);
            screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
            Settle(screen.Window);
            screen.Window.Click(AddRow(screen, "Camera"));
            Settle(screen.Window);
            Assert.False(screen.View.MenuAddPanel.IsOpen);
            screen.Tree.SelectedNode = screen.LayerNode(0);
            Settle(screen.Window);
            var pointer = PointOnTree(screen);

            screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
            Settle(screen.Window);

            Assert.True(screen.View.MenuAddPanel.IsOpen);
            var camera = AddRow(screen, "Camera");
            Assert.Same(camera, screen.View.MenuAddPanel.AnchorRow);
            var middle = screen.Window.CenterOf(camera);
            Assert.Equal(pointer.Y, middle.Y, 1.5);
        }

        [AvaloniaFact]
        public void ShiftA_PointerOutsideTheTree_PutsTheSearchFieldOnTheMiddleOfTheTargetRow()
        {
            var screen = Show();
            MoveCursorDown(screen);
            PointBesideTree(screen);

            screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
            Settle(screen.Window);

            Assert.True(screen.View.MenuAddPanel.IsOpen);
            var middle = TreeRowAnchor.CenterOf(screen.RowOf(screen.Tree.TargetNode!), screen.Window)!.Value;
            var field = SearchFieldMiddle(screen);
            Assert.Equal(middle.X, field.X, 1.5);
            Assert.Equal(middle.Y, field.Y, 1.5);
        }

        [AvaloniaFact]
        public void W_PointerOverTheTree_OpensTheMenuOfTheTargetOnThePointer()
        {
            var screen = Show();
            var pointer = PointOnTree(screen);

            screen.Window.Press(PhysicalKey.W);

            AssertMenuOnPoint(screen, screen.Tree.TargetNode!, pointer);
        }

        [AvaloniaFact]
        public void W_PointerOutsideTheTree_OpensTheMenuOnTheTargetRow()
        {
            var screen = Show();
            MoveCursorDown(screen);
            PointBesideTree(screen);

            screen.Window.Press(PhysicalKey.W);

            AssertMenuOnRow(screen, screen.Tree.TargetNode!);
        }

        [AvaloniaFact]
        public void ContextMenuKey_AfterDown_OpensTheMenuOnTheFocusedRow()
        {
            var screen = Show();
            var cursor = MoveCursorDown(screen);
            Assert.True(screen.RowOf(cursor).IsFocused);

            screen.Window.Press(PhysicalKey.ContextMenu);

            AssertMenuOnRow(screen, cursor);
        }

        [AvaloniaFact]
        public void RightClick_SelectedRowAfterDown_OpensTheMenuAtThePointerAndMovesTheCursorThere()
        {
            var screen = Show();
            var selected = screen.Tree.SelectedNode!;
            MoveCursorDown(screen);
            var point = screen.Window.CenterOf(screen.RowOf(selected));

            screen.Window.RightClick(point);

            Assert.Same(selected, screen.Tree.CursorNode);
            Assert.Same(selected, screen.Tree.SelectedNode);
            Assert.True(screen.Menu?.IsOpen);
            Assert.Equal(selected.Header, MenuTitle(screen));
            Assert.True(MenuBox(screen).Contains(point));
        }

        [AvaloniaFact]
        public void RightClick_UnderTheRows_OpensTheMenuOfTheProject()
        {
            var screen = Show();
            var last = screen.RowOf(screen.LayerNode(2));
            var under = last.TranslatePoint(new Point(last.Bounds.Width / 2, last.Bounds.Height * 3), screen.Window)!.Value;

            screen.Window.RightClick(under);

            Assert.True(screen.Menu?.IsOpen);
            Assert.Equal("Project", MenuTitle(screen));
        }

        [AvaloniaFact]
        public void Click_TheAddRowOfTheMenu_OpensTheAddPanelOfTheView()
        {
            var screen = Show();
            screen.Window.Press(PhysicalKey.W);
            var addRow = screen.Menu!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "Add"));
            addRow.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Settle(screen.Window);

            Assert.True(screen.View.MenuAddPanel.IsOpen);
            Assert.True(screen.Menu.IsOpen);
        }

        private static MenuItem AddRowOfMenu(Scene screen) => screen.Menu!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "Add"));

        private static void OpenAddPanelOfMenu(Scene screen)
        {
            screen.Window.Press(PhysicalKey.W);
            AddRowOfMenu(screen).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Settle(screen.Window);
        }

        private static Rect PanelBox(Scene screen)
        {
            var box = screen.View.MenuAddPanel.Card.GetVisualDescendants().OfType<Border>().First(border => border.Name == "PART_Surface");
            return new Rect(box.TranslatePoint(default, screen.Window)!.Value, box.Bounds.Size);
        }

        [AvaloniaFact]
        public void Click_TheAddRowOfTheMenu_OpensThePanelRightOfTheMenuWithTheSearchFieldAndTheTipOnTheRow()
        {
            var screen = Show();

            OpenAddPanelOfMenu(screen);

            var search = screen.View.MenuAddPanel.List.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "PART_Search");
            var row = AddRowOfMenu(screen);
            var rowTop = row.TranslatePoint(default, screen.Window)!.Value.Y;
            var panel = PanelBox(screen);
            var card = screen.View.MenuAddPanel.Card;
            Assert.Equal(MenuBox(screen).Right + PopupTip.Depth, panel.X, 0.51);
            Assert.Equal(rowTop, search.TranslatePoint(default, screen.Window)!.Value.Y, 0.51);
            Assert.True(card.ShowsTip);
            Assert.Equal(PopupSide.Left, card.TipEdge);
            Assert.Equal(rowTop + row.Bounds.Height / 2 - panel.Y, card.TipOffset, 0.51);
        }

        [AvaloniaFact]
        public void PointerMove_FromTheAddRowIntoThePanel_KeepsTheMenuAndThePanelOpen()
        {
            var screen = Show();
            OpenAddPanelOfMenu(screen);

            screen.Window.MouseMove(screen.Window.CenterOf(AddRowOfMenu(screen)));
            screen.Window.MouseMove(SearchFieldMiddle(screen));
            var panel = PanelBox(screen);
            screen.Window.MouseMove(new Point(panel.Center.X, panel.Bottom + 20));
            Settle(screen.Window);

            Assert.True(screen.View.MenuAddPanel.IsOpen);
            Assert.True(screen.Menu!.IsOpen);
        }

        [AvaloniaFact]
        public void Pick_InTheAddPanelOfTheMenu_ClosesThePanelAndTheMenu()
        {
            var screen = Show();
            OpenAddPanelOfMenu(screen);

            screen.Window.Click(AddRow(screen, "Camera"));
            Settle(screen.Window);

            Assert.False(screen.View.MenuAddPanel.IsOpen);
            Assert.False(screen.Menu!.IsOpen);
        }

        [AvaloniaFact]
        public void CtrlRight_OnTheCursorRow_OpensThePanelBesideTheRowWithItsTipOnTheRow()
        {
            var screen = Show();
            var box = screen.RowOf(screen.Tree.CursorNode!).Box;
            var row = new Rect(box.TranslatePoint(default, screen.Window)!.Value, box.Bounds.Size);

            screen.Window.Press(PhysicalKey.ArrowRight, RawInputModifiers.Control);
            Settle(screen.Window);

            var panel = PanelBox(screen);
            var card = screen.View.MenuAddPanel.Card;
            Assert.Equal(row.Right + PopupTip.Depth, panel.X, 0.51);
            Assert.True(card.ShowsTip);
            Assert.Equal(PopupSide.Left, card.TipEdge);
            Assert.Equal(row.Center.Y - panel.Y, card.TipOffset, 0.51);
        }

        [AvaloniaFact]
        public void Close_TheAddPanelBesideTheCursor_GivesTheFocusBackToTheCursorRow()
        {
            var screen = Show();
            var cursor = screen.Tree.CursorNode!;
            screen.Window.Press(PhysicalKey.ArrowRight, RawInputModifiers.Control);
            Assert.True(screen.View.MenuAddPanel.IsOpen);

            screen.View.MenuAddPanel.Close();
            Settle(screen.Window);

            Assert.Same(screen.RowOf(cursor), screen.Window.FocusManager!.GetFocusedElement());
        }

        [AvaloniaFact]
        public void Show_TheNewTree_HasTheToolbarOverTheRowsAndTheIdleHintsUnderThem()
        {
            var screen = Show();
            var toolbar = screen.View.GetVisualDescendants().OfType<ToolbarProjectTree>().Single();
            var rows = screen.View.Rows;

            Assert.True(toolbar.TranslatePoint(new Point(0, toolbar.Bounds.Height), screen.Window)!.Value.Y
                        <= rows.TranslatePoint(default, screen.Window)!.Value.Y);
            Assert.Equal(TreeHintMode.Idle, screen.View.HintMode);
            Assert.Equal(new[] { "move", "select", "open", "menu", "add", "inspect", "undo" },
                screen.View.HintStrip.Hints!.Select(hint => hint.Words).ToArray());
            Assert.True(screen.View.HintStrip.TranslatePoint(default, screen.Window)!.Value.Y
                        >= rows.TranslatePoint(new Point(0, rows.Bounds.Height), screen.Window)!.Value.Y);
        }

        [AvaloniaFact]
        public void W_TheMenuOpens_ShowsEscCloseThenTheIdleHintsAgain()
        {
            var screen = Show();

            screen.Window.Press(PhysicalKey.W);
            Assert.Equal(TreeHintMode.Menu, screen.View.HintMode);
            Assert.Equal(new[] { "close" }, screen.View.HintStrip.Hints!.Select(hint => hint.Words).ToArray());

            screen.Menu!.Close();
            Settle(screen.Window);

            Assert.Equal(TreeHintMode.Idle, screen.View.HintMode);
            Assert.Equal("move", screen.View.HintStrip.Hints![0].Words);
        }

        [Fact]
        public void MenuKindOf_AGroupRow_IsGroup()
        {
            var scene = CreateScene([2], s => AddKinds(s.Layer));

            Assert.Equal(RowMenuKind.Group, TreeMenuKind.Of(scene.Group<EntitiesGroup>(0)));
        }

        [Fact]
        public void MenuKindOf_ALayerAndAComposition_IsComposable()
        {
            var scene = CreateScene([2], s => AddKinds(s.Layer));

            Assert.Equal(RowMenuKind.Composable, TreeMenuKind.Of(scene.LayerNodeOfA(0)));
            Assert.Equal(RowMenuKind.Composable, TreeMenuKind.Of(scene.NodeA));
        }

        [Fact]
        public void MenuKindOf_AnItemOfALayer_IsSlot()
        {
            var scene = CreateScene([2], s => AddKinds(s.Layer));

            Assert.Equal(RowMenuKind.Slot, TreeMenuKind.Of(scene.Group<EntitiesGroup>(0).Children[0]));
        }
    }
}
