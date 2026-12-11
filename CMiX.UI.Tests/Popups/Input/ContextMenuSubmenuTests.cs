// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Popups.Input
{
    // The submenu of a context menu opens BesideEntry: beside the card of the menu, with its first entry at the height of its entry.
    // A pick in the submenu closes the whole chain. A move into the submenu keeps the menu open.
    public class ContextMenuSubmenuTests
    {
        // The headless screen is 1920 wide. The owner fills a window of that width.
        private const double ScreenWidth = 1920;

        private sealed class Scene
        {
            public Window Window { get; init; } = null!;
            public ContextMenu Menu { get; init; } = null!;
            public MenuItem More { get; init; } = null!;
            public MenuItem Inner { get; init; } = null!;
        }

        // A menu with an entry Rename and an entry More. More opens a submenu with the entries Inner and Other.
        private static ContextMenu NewMenu(MenuItem more) => new() { ItemsSource = new object[] { new MenuItem { Header = "Rename" }, more } };

        private static (MenuItem More, MenuItem Inner) NewEntries()
        {
            var inner = new MenuItem { Header = "Inner" };
            var more = new MenuItem { Header = "More", Items = { inner, new MenuItem { Header = "Other" } } };
            return (more, inner);
        }

        // Opens the menu UnderCursor at the point, as a context menu of the Studio opens.
        private static Scene OpenMenuAt(Point point)
        {
            var (more, inner) = NewEntries();
            var menu = NewMenu(more);
            var owner = new Border { Background = Brushes.Transparent, ContextMenu = menu };
            var window = TestWindow.Show(owner, ScreenWidth, 600);
            PopupAnchoring.Use(menu, PopupPlace.UnderCursor, PopupAnchor.Point(point, null));
            menu.Open(owner);
            Dispatcher.UIThread.RunJobs();
            return new Scene { Window = window, Menu = menu, More = more, Inner = inner };
        }

        private static void OpenSubmenu(MenuItem entry)
        {
            entry.IsSubMenuOpen = true;
            Dispatcher.UIThread.RunJobs();
        }

        private static Rect RectIn(Window window, Control control) =>
            new(control.TranslatePoint(default, window)!.Value, control.Bounds.Size);

        // The visible card of a popup frame: the fill inside the room of the shadow.
        private static Rect CardIn(Window window, Visual frameHost) =>
            RectIn(window, frameHost.GetVisualDescendants().OfType<BorderPositioned>().First(part => part.Name == "PART_Surface"));

        private static Popup SubmenuOf(MenuItem entry) => Parts.Find<Popup>(entry, "PART_Popup");

        [AvaloniaFact]
        public void Open_ASubmenu_PutsItsCardBesideTheMenuAndItsFirstEntryAtTheEntryHeight()
        {
            var screen = OpenMenuAt(new Point(300, 200));

            OpenSubmenu(screen.More);

            var menuCard = CardIn(screen.Window, screen.Menu);
            var submenuCard = CardIn(screen.Window, SubmenuOf(screen.More).Child!);
            Assert.Equal(menuCard.Right, submenuCard.Left, 0.51);
            Assert.Equal(RectIn(screen.Window, screen.More).Top, RectIn(screen.Window, screen.Inner).Top, 0.51);
            Assert.Equal(PopupSide.Right, PopupAnchoring.GetSide(SubmenuOf(screen.More)));
        }

        [AvaloniaFact]
        public void Open_ASubmenuNearTheRightEdgeOfTheScreen_PutsItsCardOnTheLeftOfTheMenu()
        {
            var screen = OpenMenuAt(new Point(ScreenWidth - 120, 200));

            OpenSubmenu(screen.More);

            var menuCard = CardIn(screen.Window, screen.Menu);
            var submenuCard = CardIn(screen.Window, SubmenuOf(screen.More).Child!);
            Assert.Equal(menuCard.Left, submenuCard.Right, 0.51);
            Assert.Equal(RectIn(screen.Window, screen.More).Top, RectIn(screen.Window, screen.Inner).Top, 0.51);
            Assert.Equal(PopupSide.Left, PopupAnchoring.GetSide(SubmenuOf(screen.More)));
        }

        [AvaloniaTheory]
        [InlineData(Key.Right)]
        [InlineData(Key.Enter)]
        public void Key_OnAnEntryWithASubmenu_OpensTheSubmenuBesideTheMenu(Key key)
        {
            var screen = OpenMenuAt(new Point(300, 200));

            KeyInput.PressOnFocus(screen.Menu, Key.Down, 2);
            KeyInput.PressOnFocus(screen.Menu, key);

            Assert.True(screen.More.IsSubMenuOpen);
            Assert.Equal(CardIn(screen.Window, screen.Menu).Right, CardIn(screen.Window, SubmenuOf(screen.More).Child!).Left, 0.51);
        }

        [AvaloniaFact]
        public void Click_OnAnEntryOfASubmenuOfAMenuInAPopup_ClosesTheSubmenuTheMenuAndThePopup()
        {
            var (more, inner) = NewEntries();
            var menu = NewMenu(more);
            var owner = new Border { Width = 200, Height = 30, Background = Brushes.Gray, ContextMenu = menu };
            var opener = new Button
            {
                Content = "Open", Width = 120, Height = 24,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
            };
            var panel = new Popup { Child = owner, PlacementTarget = opener, IsLightDismissEnabled = false };
            var window = TestWindow.Show(new Panel { Children = { opener, panel } }, ScreenWidth, 600);
            PopupAnchoring.Use(panel, PopupPlace.UnderButton, PopupAnchor.Button(opener));
            panel.Open();
            Dispatcher.UIThread.RunJobs();
            PopupAnchoring.Use(menu, PopupPlace.UnderCursor, PopupAnchor.Point(new Point(300, 200), null));
            menu.Open(owner);
            Dispatcher.UIThread.RunJobs();
            OpenSubmenu(more);

            PointerInput.Click(window, inner, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.False(more.IsSubMenuOpen);
            Assert.False(menu.IsOpen);
            Assert.False(panel.IsOpen);
        }

        // A move over the submenu itself does not reach the window, so the point is on the window just under the submenu card.
        [AvaloniaFact]
        public void PointerAway_FromTheEntryIntoTheSubmenu_KeepsTheMenuAndTheSubmenuOpen()
        {
            var screen = OpenMenuAt(new Point(300, 200));
            OpenSubmenu(screen.More);
            var submenuCard = CardIn(screen.Window, SubmenuOf(screen.More).Child!);
            Assert.True(submenuCard.Right - 10 - CardIn(screen.Window, screen.Menu).Right > PointerAwayCloser.DefaultDistance);

            PointerInput.Move(screen.Window, PointerInput.CenterOf(screen.Window, screen.More));
            PointerInput.Move(screen.Window, new Point(submenuCard.Right - 10, submenuCard.Bottom + 30));

            Assert.True(screen.More.IsSubMenuOpen);
            Assert.True(screen.Menu.IsOpen);
        }
    }
}
