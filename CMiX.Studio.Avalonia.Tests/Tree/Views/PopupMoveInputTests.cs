// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.UI.Drag;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeTestScreen;

namespace CMiX.Studio.Avalonia.Tests.Tree.Views
{
    // The menu and the Add panel of the tree with the headless mouse: the press goes through the hit test, as in the Studio.
    // The headless platform shows a popup in the overlay layer of the window, so the top level of the popup is the window.
    public class PopupMoveInputTests : IDisposable
    {
        private static readonly Vector Distance = new(40, 30);

        private readonly TestWindows windows = new();
        private TreeMainScreen? screen;

        public void Dispose()
        {
            screen?.View.Menu?.Close();
            screen?.View.MenuAddPanel.Close();
            windows.Dispose();
            Dispatcher.UIThread.RunJobs();
        }

        private TreeMainScreen Show()
        {
            screen = TreeMainScreen.Show(windows, panel: PanelChoice.Tree);
            screen.Tree.SelectedNode = screen.LayerNode(0);
            Settle(screen.Window);
            return screen;
        }

        private static EntryTree EntryOf(TreeMainScreen screen, TreeNode node) => Assert.IsType<EntryTree>(screen.View.Entries.EntryOf(node));

        private static ContextMenu OpenTreeMenu(TreeMainScreen screen)
        {
            screen.Window.RightClick(screen.Window.CenterOf(EntryOf(screen, screen.LayerNode(1))));
            var menu = screen.View.Menu!;
            Assert.True(menu.IsOpen);
            return menu;
        }

        // Shift+A with the pointer on an entry opens the Add panel under the cursor.
        private static PanelAdd OpenAddPanelUnderTheCursor(TreeMainScreen screen)
        {
            screen.Window.MouseMove(screen.Window.CenterOf(EntryOf(screen, screen.LayerNode(1))));
            Settle(screen.Window);
            screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
            var panel = screen.View.MenuAddPanel;
            Assert.True(panel.IsOpen);
            return panel;
        }

        private static Control TitleIn(Visual host) =>
            host.GetVisualDescendants().OfType<Control>().Single(part => part.Name == "PART_Title" && part.IsEffectivelyVisible);

        private static TextBlock TitleTextIn(Visual host) =>
            host.GetVisualDescendants().OfType<TextBlock>().Single(part => part.Name == "PART_TitleText" && part.IsEffectivelyVisible);

        // On the first letters of the title.
        private static (Control Part, Point At) OnTheText(Visual host)
        {
            var text = TitleTextIn(host);
            return (text, new Point(text.Padding.Left + 8, text.Bounds.Height / 2));
        }

        // On the title entry, right of the text.
        private static (Control Part, Point At) OnTheEmptyPart(Visual host)
        {
            var title = TitleIn(host);
            return (title, new Point(title.Bounds.Width - 6, 6));
        }

        private static void Render(TopLevel root)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            root.UpdateLayout();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }

        private static void ClickTheMiddle(Control control)
        {
            var root = TopLevel.GetTopLevel(control)!;
            var at = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), root)!.Value;
            Render(root);
            root.MouseMove(at);
            root.MouseDown(at, MouseButton.Left);
            root.MouseUp(at, MouseButton.Left);
            Render(root);
        }

        // A press, a move shorter than the drag distance, a move to the distance and a release of the headless mouse.
        private static void Drag((Control Part, Point At) on, Vector distance)
        {
            var root = TopLevel.GetTopLevel(on.Part)!;
            var at = on.Part.TranslatePoint(on.At, root)!.Value;
            Render(root);
            root.MouseMove(at);
            Render(root);
            root.MouseDown(at, MouseButton.Left);
            Render(root);
            root.MouseMove(at + distance / 4, RawInputModifiers.LeftMouseButton);
            Render(root);
            root.MouseMove(at + distance, RawInputModifiers.LeftMouseButton);
            Render(root);
            root.MouseUp(at + distance, MouseButton.Left);
            Render(root);
        }

        private static PixelPoint ScreenOrigin(Visual host) => TitleIn(host).PointToScreen(default);

        private static PixelVector Pixels(Vector distance) => new((int)distance.X, (int)distance.Y);

        [AvaloniaFact]
        public void Drag_TheTitleTextOfTheTreeMenu_MovesTheMenu()
        {
            var menu = OpenTreeMenu(Show());
            var before = ScreenOrigin(menu);

            Drag(OnTheText(menu), Distance);

            Assert.Equal(before + Pixels(Distance), ScreenOrigin(menu));
            Assert.True(menu.IsOpen);
        }

        // The title entry has no fill, so the hit test finds the surface under it, not PART_Title.
        [AvaloniaFact]
        public void Drag_TheEmptyPartOfTheTitleOfTheTreeMenu_MovesTheMenu()
        {
            var menu = OpenTreeMenu(Show());
            var before = ScreenOrigin(menu);

            Drag(OnTheEmptyPart(menu), Distance);

            Assert.Equal(before + Pixels(Distance), ScreenOrigin(menu));
            Assert.True(menu.IsOpen);
        }

        [AvaloniaFact]
        public void Drag_TheTitle_ShowsTheMoveCursorUntilTheRelease()
        {
            var menu = OpenTreeMenu(Show());
            var title = TitleIn(menu);
            var root = TopLevel.GetTopLevel(title)!;
            var at = title.TranslatePoint(OnTheText(menu).At, root)!.Value;
            Render(root);
            root.MouseMove(at);
            root.MouseDown(at, MouseButton.Left);
            Render(root);

            root.MouseMove(at + Distance, RawInputModifiers.LeftMouseButton);
            Render(root);

            Assert.Equal(StandardCursorType.SizeAll, DragCursorMoveWindow.Type);
            Assert.NotNull(title.Cursor);

            root.MouseUp(at + Distance, MouseButton.Left);
            Render(root);

            Assert.False(title.IsSet(InputElement.CursorProperty));
        }

        [AvaloniaFact]
        public void Click_OnTheTitle_KeepsTheArrow()
        {
            var menu = OpenTreeMenu(Show());
            var title = TitleIn(menu);
            var root = TopLevel.GetTopLevel(title)!;
            var at = title.TranslatePoint(OnTheText(menu).At, root)!.Value;
            Render(root);
            root.MouseMove(at);
            root.MouseDown(at, MouseButton.Left);
            Render(root);

            Assert.False(title.IsSet(InputElement.CursorProperty));

            root.MouseUp(at, MouseButton.Left);
            Render(root);

            Assert.False(title.IsSet(InputElement.CursorProperty));
        }

        [AvaloniaFact]
        public void InputHitTest_OnTheEmptyPartOfTheTitle_FindsThePartOfTheTitle()
        {
            var screen = Show();
            var menu = OpenTreeMenu(screen);
            var (part, at) = OnTheEmptyPart(menu);
            Render(screen.Window);

            var hit = screen.Window.InputHitTest(part.TranslatePoint(at, screen.Window)!.Value) as Visual;

            Assert.Contains(TitleIn(menu), hit!.GetSelfAndVisualAncestors());
        }

        [AvaloniaFact]
        public void Drag_TheTitleTextOfTheAddPanelUnderTheCursor_MovesThePanel()
        {
            var panel = OpenAddPanelUnderTheCursor(Show());
            var before = ScreenOrigin(panel.Card);

            Drag(OnTheText(panel.Card), Distance);

            Assert.Equal(before + Pixels(Distance), ScreenOrigin(panel.Card));
            Assert.True(panel.IsOpen);
        }

        [AvaloniaFact]
        public void Drag_TheEmptyPartOfTheTitleOfTheAddPanelUnderTheCursor_MovesThePanel()
        {
            var panel = OpenAddPanelUnderTheCursor(Show());
            var before = ScreenOrigin(panel.Card);

            Drag(OnTheEmptyPart(panel.Card), Distance);

            Assert.Equal(before + Pixels(Distance), ScreenOrigin(panel.Card));
            Assert.True(panel.IsOpen);
        }

        [AvaloniaFact]
        public void Drag_TheTitleThenScroll_KeepsTheMovedCard()
        {
            var screen = Show();
            // The top level has fewer entries than the list shows, so the list shows fewer to scroll.
            screen.View.MenuAddPanel.List.VisibleEntries = 3;
            var panel = OpenAddPanelUnderTheCursor(screen);
            var scroll = panel.List.GetVisualDescendants().OfType<ScrollViewer>().Single(viewer => viewer.Name == "PART_Scroll");
            Drag(OnTheText(panel.Card), Distance);
            var moved = ScreenOrigin(panel.Card);

            screen.Window.MouseWheel(screen.Window.CenterOf(panel.List.EntryVisuals[2]), new Vector(0, -1));
            Render(screen.Window);

            Assert.True(scroll.Offset.Y > 0, "The list scrolls.");
            Assert.Equal(moved, ScreenOrigin(panel.Card));
            Assert.True(panel.IsOpen);
        }

        // The light dismiss of the Avalonia popup of the flyout closes the panel: the entry is not inside the flyout.
        [AvaloniaFact]
        public void Click_TheAddEntryOfTheTreeMenuWithThePanelOpen_KeepsThePanelOpen()
        {
            var screen = Show();
            var menu = OpenTreeMenu(screen);
            var addEntry = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "Add"));
            ClickTheMiddle(addEntry);
            Assert.True(screen.View.MenuAddPanel.IsOpen);

            ClickTheMiddle(addEntry);

            Assert.True(screen.View.MenuAddPanel.IsOpen);
            Assert.True(menu.IsOpen);
        }

        // Escape closes the panel beside the Add entry: the light dismiss of its popup is off, and the list still ends the panel.
        [AvaloniaFact]
        public void Press_EscapeWithThePanelBesideTheAddEntry_ClosesThePanel()
        {
            var screen = Show();
            var menu = OpenTreeMenu(screen);
            var addEntry = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "Add"));
            ClickTheMiddle(addEntry);
            Assert.True(screen.View.MenuAddPanel.IsOpen);

            screen.Window.Press(PhysicalKey.Escape);
            Render(screen.Window);

            Assert.False(screen.View.MenuAddPanel.IsOpen);
        }
    }
}
