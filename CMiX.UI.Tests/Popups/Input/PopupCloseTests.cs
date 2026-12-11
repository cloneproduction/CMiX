// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Popups.Input
{
    // The close rule of a popup at a place: the pointer away, the chain of a parent and its child, Escape, a pick, the focus,
    // the deactivated window, and a press outside.
    public class PopupCloseTests
    {
        private static readonly Point Far = new(880, 580);

        // The child opens at this point, far from the parent.
        private static readonly Point ChildPoint = new(600, 300);

        private sealed class Scene
        {
            public Window Window { get; init; } = null!;
            public Button Opener { get; init; } = null!;
            public Popup Parent { get; init; } = null!;
            public Button Inner { get; init; } = null!;
            public Popup Child { get; init; } = null!;
            public Button ChildPick { get; init; } = null!;
        }

        // A button opens a parent popup under it. A button in the parent opens a child popup at ChildPoint.
        private static Scene Show()
        {
            var opener = new Button
            {
                Content = "Open", Width = 120, Height = 24,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(40, 20, 0, 0),
            };
            var inner = new Button { Content = "Inner", Width = 100, Height = 24 };
            var childPick = new Button { Content = "Pick", Width = 80, Height = 24 };
            var child = new Popup
            {
                Child = Card(childPick, 100),
                PlacementTarget = inner,
                IsLightDismissEnabled = false,
            };
            var parent = new Popup
            {
                Child = Card(new StackPanel { Children = { inner, child } }, 200),
                PlacementTarget = opener,
                IsLightDismissEnabled = false,
            };
            var window = TestWindow.Show(new Panel { Children = { opener, parent } }, 900, 600);
            PopupAnchoring.Use(parent, PopupPlace.UnderButton, PopupAnchor.Button(opener));
            PopupAnchoring.Use(child, PopupPlace.UnderCursor, PopupAnchor.Point(ChildPoint, null));
            return new Scene { Window = window, Opener = opener, Parent = parent, Inner = inner, Child = child, ChildPick = childPick };
        }

        private static Border Card(Control content, double width) =>
            new() { Width = width, Height = 100, Background = Brushes.Gray, Child = content };

        private static void Open(Popup popup)
        {
            popup.Open();
            Dispatcher.UIThread.RunJobs();
        }

        private static Scene ShowBothOpen()
        {
            var screen = Show();
            Open(screen.Parent);
            Open(screen.Child);
            return screen;
        }

        [AvaloniaFact]
        public void PointerAway_FarFromThePopupAndItsOpener_ClosesThePopup()
        {
            var screen = Show();
            Open(screen.Parent);

            PointerInput.Move(screen.Window, Far);

            Assert.False(screen.Parent.IsOpen);
        }

        [AvaloniaFact]
        public void PointerAway_WithClosesOnPointerAwayFalse_KeepsThePopupOpen()
        {
            var screen = Show();
            PopupClose.SetClosesOnPointerAway(screen.Parent, false);
            Open(screen.Parent);

            PointerInput.Move(screen.Window, Far);

            Assert.True(screen.Parent.IsOpen);
        }

        [AvaloniaFact]
        public void PointerAway_ABiggerDistance_KeepsThePopupOpenFartherAway()
        {
            var screen = Show();
            PopupClose.SetPointerAwayDistance(screen.Parent, 2000);
            Open(screen.Parent);

            PointerInput.Move(screen.Window, Far);

            Assert.True(screen.Parent.IsOpen);
        }

        [AvaloniaFact]
        public void PointerAway_OverAChildFarFromTheParent_KeepsTheParentOpen()
        {
            var screen = ShowBothOpen();

            PointerInput.Move(screen.Window, ChildPoint);

            Assert.True(screen.Child.IsOpen);
            Assert.True(screen.Parent.IsOpen);

            PointerInput.Move(screen.Window, Far);

            Assert.False(screen.Child.IsOpen);
            Assert.False(screen.Parent.IsOpen);
        }

        [AvaloniaFact]
        public void Escape_InAChild_ClosesOnlyTheChild()
        {
            var screen = ShowBothOpen();

            KeyInput.Press(screen.ChildPick, Key.Escape);

            Assert.False(screen.Child.IsOpen);
            Assert.True(screen.Parent.IsOpen);
        }

        [AvaloniaFact]
        public void Click_OnAButtonOfAChild_ClosesTheChain()
        {
            var screen = ShowBothOpen();

            screen.ChildPick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();

            Assert.False(screen.Child.IsOpen);
            Assert.False(screen.Parent.IsOpen);
        }

        [AvaloniaFact]
        public void Picked_InAChild_ClosesTheChain()
        {
            var screen = ShowBothOpen();

            PopupClose.RaisePicked(screen.ChildPick);
            Dispatcher.UIThread.RunJobs();

            Assert.False(screen.Child.IsOpen);
            Assert.False(screen.Parent.IsOpen);
        }

        [AvaloniaFact]
        public void Click_OnAButtonOfAPlainPopup_ClosesThePopup()
        {
            var screen = Show();
            Open(screen.Parent);

            screen.Inner.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();

            Assert.False(screen.Parent.IsOpen);
        }

        [AvaloniaFact]
        public void Click_OnAButtonWithClosesOnClickFalse_KeepsThePopupOpen()
        {
            var screen = Show();
            PopupClose.SetClosesOnClick(screen.Parent, false);
            Open(screen.Parent);

            screen.Inner.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();

            Assert.True(screen.Parent.IsOpen);
        }

        [AvaloniaFact]
        public void Click_OnAButtonOfAChildOfAParentWithClosesOnClickFalse_ClosesOnlyTheChild()
        {
            var screen = Show();
            PopupClose.SetClosesOnClick(screen.Parent, false);
            Open(screen.Parent);
            Open(screen.Child);

            screen.ChildPick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();

            Assert.False(screen.Child.IsOpen);
            Assert.True(screen.Parent.IsOpen);
        }

        [AvaloniaFact]
        public void Picked_WithClosesOnClickFalse_ClosesThePopup()
        {
            var screen = Show();
            PopupClose.SetClosesOnClick(screen.Parent, false);
            Open(screen.Parent);

            PopupClose.RaisePicked(screen.Inner);
            Dispatcher.UIThread.RunJobs();

            Assert.False(screen.Parent.IsOpen);
        }

        [AvaloniaFact]
        public void Close_TheParent_ClosesTheChild()
        {
            var screen = ShowBothOpen();

            screen.Parent.Close();
            Dispatcher.UIThread.RunJobs();

            Assert.False(screen.Child.IsOpen);
        }

        [AvaloniaFact]
        public void Escape_InThePopup_GivesTheFocusBackToTheOpener()
        {
            var screen = Show();
            Open(screen.Parent);
            screen.Inner.Focus();
            Assert.True(screen.Inner.IsFocused);

            KeyInput.Press(screen.Inner, Key.Escape);

            Assert.False(screen.Parent.IsOpen);
            Assert.True(screen.Opener.IsFocused);
        }

        [AvaloniaFact]
        public void Escape_InAChild_GivesTheFocusBackToTheButtonOfTheParent()
        {
            var screen = ShowBothOpen();
            screen.ChildPick.Focus();

            KeyInput.Press(screen.ChildPick, Key.Escape);

            Assert.True(screen.Inner.IsFocused);
        }

        // The card of an add panel closes while the user types in the search field of the panel.
        [AvaloniaFact]
        public void Close_AChildWhileAFieldOfTheParentHasTheFocus_KeepsTheFocusInTheField()
        {
            var screen = Show();
            var field = new TextBox();
            ((Panel)screen.Inner.Parent!).Children.Add(field);
            Open(screen.Parent);
            Open(screen.Child);
            field.Focus();
            Assert.True(field.IsFocused);

            screen.Child.Close();
            Dispatcher.UIThread.RunJobs();

            Assert.True(field.IsFocused);
        }

        [AvaloniaFact]
        public void WindowDeactivated_WhileThePopupIsOpen_ClosesThePopup()
        {
            var screen = ShowBothOpen();

            // What Windows calls when the user clicks in another application. The callback is internal to Avalonia.
            var deactivated = (System.Action)typeof(IWindowBaseImpl).GetProperty("Deactivated")!.GetValue(screen.Window.PlatformImpl)!;
            deactivated();
            Dispatcher.UIThread.RunJobs();

            Assert.False(screen.Child.IsOpen);
            Assert.False(screen.Parent.IsOpen);
        }

        [AvaloniaFact]
        public void PressOutside_AParentAndAChild_ClosesEachOnce()
        {
            var screen = ShowBothOpen();
            PopupClose.SetClosesOnPointerAway(screen.Parent, false);
            PopupClose.SetClosesOnPointerAway(screen.Child, false);
            var parentCloses = 0;
            var childCloses = 0;
            screen.Parent.Closed += (_, _) => parentCloses++;
            screen.Child.Closed += (_, _) => childCloses++;

            PointerInput.Click(screen.Window, Far);

            Assert.False(screen.Parent.IsOpen);
            Assert.False(screen.Child.IsOpen);
            Assert.Equal(1, parentCloses);
            Assert.Equal(1, childCloses);
        }

        [AvaloniaFact]
        public void Enter_InAListPickerSearchInAPopup_ClosesThePopup()
        {
            var picks = 0;
            var picker = new ListPickerSearch
            {
                ItemsSource = new[] { "Sphere", "Cube" },
                ItemCommand = new RelayCommand<object>(_ => picks++),
                Width = 200,
            };
            var opener = new Button { Content = "Swap", Width = 120, Height = 24, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            var popup = new Popup { Child = picker, PlacementTarget = opener, IsLightDismissEnabled = false };
            TestWindow.Show(new Panel { Children = { opener, popup } }, 900, 600);
            PopupAnchoring.Use(popup, PopupPlace.UnderButton, PopupAnchor.Button(opener));
            Open(popup);

            var search = picker.GetVisualDescendants().OfType<TextBox>().First(box => box.Name == "PART_Search");
            KeyInput.Press(search, Key.Enter);

            Assert.Equal(1, picks);
            Assert.False(popup.IsOpen);
        }

        [AvaloniaFact]
        public void PointerAway_ATogglePopupWithoutClosesOnPointerAway_StaysOpen()
        {
            var toggle = new ToggleButton { Content = "Open", Width = 120, Height = 24, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            var popup = new Popup { Child = Card(new TextBlock { Text = "Panel" }, 200) };
            TogglePopup.SetToggle(popup, toggle);
            var window = TestWindow.Show(new Panel { Children = { toggle, popup } }, 900, 600);
            PopupAnchoring.SetPlace(popup, PopupPlace.UnderButton);
            PopupClose.SetClosesOnPointerAway(popup, false);
            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            PointerInput.Move(window, Far);

            Assert.True(popup.IsOpen);
            Assert.True(toggle.IsChecked);
        }

        // The Add panel beside the Add entry of a menu: a flyout that is the child of a context menu.
        private sealed class MenuScreen
        {
            public Window Window { get; init; } = null!;
            public ContextMenu Menu { get; init; } = null!;
            public MenuItem AddEntry { get; init; } = null!;
            public Flyout Panel { get; init; } = null!;
            public Button PanelPick { get; init; } = null!;
        }

        private static MenuScreen ShowMenuWithPanel()
        {
            var addEntry = new MenuItem { Header = "Add" };
            var menu = new ContextMenu
            {
                ItemsSource = new[] { addEntry, new MenuItem { Header = "Rename" } },
            };
            var owner = new Border { Width = 200, Height = 30, Background = Brushes.Gray, ContextMenu = menu, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            var window = TestWindow.Show(owner, 900, 600);
            PopupAnchoring.Use(menu, PopupPlace.UnderCursor, PopupAnchor.Point(new Point(100, 100), null));
            menu.Open(owner);
            Dispatcher.UIThread.RunJobs();

            var panelPick = new Button { Content = "Sphere", Width = 80, Height = 24 };
            var panel = new Flyout { Content = new Border { Width = 300, Height = 400, Background = Brushes.Gray, Child = panelPick } };
            PopupAnchoring.Use(panel, PopupPlace.BesideEntry, PopupAnchor.Entry(addEntry, menu));
            panel.ShowAt(addEntry);
            Dispatcher.UIThread.RunJobs();
            return new MenuScreen { Window = window, Menu = menu, AddEntry = addEntry, Panel = panel, PanelPick = panelPick };
        }

        // A point on the window under the panel: near the panel and far from the menu. A move over the panel itself does not reach the window.
        private static Point UnderThePanel(MenuScreen screen)
        {
            var content = (Control)screen.Panel.Content!;
            return content.TranslatePoint(new Point(content.Bounds.Width - 10, content.Bounds.Height + 30), screen.Window)!.Value;
        }

        [AvaloniaFact]
        public void PointerAway_NearTheAddPanelOfAMenu_KeepsTheMenuOpen()
        {
            var screen = ShowMenuWithPanel();
            Assert.True(screen.Menu.IsOpen);
            Assert.True(screen.Panel.IsOpen);

            PointerInput.Move(screen.Window, UnderThePanel(screen));

            Assert.True(screen.Panel.IsOpen);
            Assert.True(screen.Menu.IsOpen);
        }

        [AvaloniaFact]
        public void Escape_InTheAddPanelOfAMenu_ClosesOnlyThePanel()
        {
            var screen = ShowMenuWithPanel();

            KeyInput.Press(screen.PanelPick, Key.Escape);

            Assert.False(screen.Panel.IsOpen);
            Assert.True(screen.Menu.IsOpen);
        }

        [AvaloniaFact]
        public void Picked_InTheAddPanelOfAMenu_ClosesThePanelAndTheMenu()
        {
            var screen = ShowMenuWithPanel();

            PopupClose.RaisePicked(screen.PanelPick);
            Dispatcher.UIThread.RunJobs();

            Assert.False(screen.Panel.IsOpen);
            Assert.False(screen.Menu.IsOpen);
        }

        // A ComboBox in a panel: its list is a child of the panel.
        [AvaloniaFact]
        public void PointerAway_OverTheListOfAComboBoxInAPanel_KeepsThePanelOpen()
        {
            var combo = new ComboBox
            {
                Theme = new ControlTheme(typeof(ComboBox))
                {
                    BasedOn = (ControlTheme)Application.Current!.FindResource(typeof(ComboBox))!,
                    Children =
                    {
                        new Style(x => x.Nesting().Template().OfType<Popup>().Name("PART_Popup"))
                        {
                            Setters = { new Setter(PopupAnchoring.PlaceProperty, PopupPlace.UnderButton) },
                        },
                    },
                },
                Width = 150,
                MaxDropDownHeight = 1000,
                ItemsSource = Enumerable.Range(0, 20).Select(i => $"Item {i}").ToList(),
                SelectedIndex = 0,
            };
            var opener = new Button { Content = "Open", Width = 120, Height = 24, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            var panel = new Popup { Child = Card(combo, 200), PlacementTarget = opener, IsLightDismissEnabled = false };
            var window = TestWindow.Show(new Panel { Children = { opener, panel } }, 900, 900);
            PopupAnchoring.Use(panel, PopupPlace.UnderButton, PopupAnchor.Button(opener));
            Open(panel);
            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            var list = (Control)combo.GetVisualDescendants().OfType<Popup>().First(popup => popup.Name == "PART_Popup").Child!;
            var bottom = list.TranslatePoint(new Point(list.Bounds.Width / 2, list.Bounds.Height - 10), window)!.Value;
            Assert.True(bottom.Y > 300);
            PointerInput.Move(window, bottom);

            Assert.True(combo.IsDropDownOpen);
            Assert.True(panel.IsOpen);
        }

        // The main menu bar: File at the start, and Edit far along the bar, farther than the pointer away distance from File and its card.
        private sealed class BarScreen
        {
            public Window Window { get; init; } = null!;
            public Menu Bar { get; init; } = null!;
            public MenuItem File { get; init; } = null!;
            public MenuItem FileEntry { get; init; } = null!;
            public MenuItem SaveEntry { get; init; } = null!;
            public MenuItem Edit { get; init; } = null!;
        }

        private static BarScreen ShowBarWithFileOpen()
        {
            var fileEntry = new MenuItem { Header = "Open" };
            var saveEntry = new MenuItem { Header = "Save" };
            var file = new MenuItem { Header = "File", Theme = Tokens.Theme("MenuItemTop"), ItemsSource = new object[] { fileEntry, saveEntry } };
            var edit = new MenuItem
            {
                Header = "Edit",
                Theme = Tokens.Theme("MenuItemTop"),
                Margin = new Thickness(500, 0, 0, 0),
                ItemsSource = new object[] { new MenuItem { Header = "Undo" } },
            };
            var bar = new Menu
            {
                ItemsSource = new object[] { file, edit },
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(40, 20, 0, 0),
            };
            var window = TestWindow.Show(bar, 900, 600);
            TestWindow.Render();
            PointerInput.Click(window, MiddleOf(window, file));
            Assert.True(file.IsSubMenuOpen);
            Assert.True(bar.IsOpen);
            return new BarScreen { Window = window, Bar = bar, File = file, FileEntry = fileEntry, SaveEntry = saveEntry, Edit = edit };
        }

        // The entry Open of the File menu opens a submenu with the entry Recent.
        private static BarScreen ShowBarWithASubmenuOpen()
        {
            var screen = ShowBarWithFileOpen();
            screen.FileEntry.Items.Add(new MenuItem { Header = "Recent" });
            screen.FileEntry.IsSubMenuOpen = true;
            Dispatcher.UIThread.RunJobs();
            TestWindow.Render();
            return screen;
        }

        private static Point MiddleOf(Window window, Control control) =>
            control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

        private static Popup DropdownOf(MenuItem item) => Parts.Find<Popup>(item, "PART_Popup");

        [AvaloniaFact]
        public void PointerAway_AlongTheMenuBar_KeepsTheMenuOpenAndTheHoverOpensTheNextItem()
        {
            var screen = ShowBarWithFileOpen();
            var betweenTheItems = MiddleOf(screen.Window, screen.Edit) - new Point(200, 0);

            PointerInput.Move(screen.Window, betweenTheItems);

            Assert.True(screen.File.IsSubMenuOpen);

            PointerInput.Move(screen.Window, MiddleOf(screen.Window, screen.Edit));

            Assert.False(screen.File.IsSubMenuOpen);
            Assert.True(screen.Edit.IsSubMenuOpen);
            Assert.True(screen.Bar.IsOpen);
        }

        [AvaloniaFact]
        public void PointerAway_FarFromTheMenuBar_ClosesTheBar()
        {
            var screen = ShowBarWithFileOpen();

            PointerInput.Move(screen.Window, Far);

            Assert.False(screen.File.IsSubMenuOpen);
            Assert.False(screen.Bar.IsOpen);
        }

        [AvaloniaFact]
        public void Escape_InTheDropdownOfTheMenuBar_ClosesTheBar()
        {
            var screen = ShowBarWithFileOpen();

            KeyInput.Press(screen.FileEntry, Key.Escape);

            Assert.False(screen.File.IsSubMenuOpen);
            Assert.False(screen.Bar.IsOpen);
        }

        // A move over the submenu itself does not reach the window, so the point is on the window just under the submenu card.
        [AvaloniaFact]
        public void PointerAway_IntoTheSubmenuOfAnEntryOfTheMenuBar_KeepsTheBarAndTheSubmenuOpen()
        {
            var screen = ShowBarWithFileOpen();
            // Many entries put the point under the submenu far from the bar too.
            foreach (var index in Enumerable.Range(0, 10))
                screen.FileEntry.Items.Add(new MenuItem { Header = $"Recent {index}" });
            screen.FileEntry.IsSubMenuOpen = true;
            Dispatcher.UIThread.RunJobs();
            var submenu = (Control)DropdownOf(screen.FileEntry).Child!;
            var dropdown = (Control)DropdownOf(screen.File).Child!;
            var underTheSubmenu = submenu.TranslatePoint(new Point(submenu.Bounds.Width - 10, submenu.Bounds.Height + 20), screen.Window)!.Value;
            Assert.True(underTheSubmenu.X - dropdown.TranslatePoint(new Point(dropdown.Bounds.Width, 0), screen.Window)!.Value.X > PointerAwayCloser.DefaultDistance);

            PointerInput.Move(screen.Window, underTheSubmenu);

            Assert.True(screen.FileEntry.IsSubMenuOpen);
            Assert.True(screen.File.IsSubMenuOpen);
            Assert.True(screen.Bar.IsOpen);
        }

        [AvaloniaFact]
        public void Click_OnTheEntryOfAnOpenSubmenu_KeepsTheSubmenuOpen()
        {
            var screen = ShowBarWithASubmenuOpen();

            PointerInput.Click(screen.Window, MiddleOf(screen.Window, screen.FileEntry));

            Assert.True(screen.FileEntry.IsSubMenuOpen);
            Assert.True(DropdownOf(screen.FileEntry).IsOpen);
        }

        [AvaloniaFact]
        public void Click_OnTheEntryOfAnOpenSubmenu_RunsNoEntryAndKeepsTheMenuOpen()
        {
            var screen = ShowBarWithASubmenuOpen();
            var clicks = 0;
            screen.Bar.AddHandler(MenuItem.ClickEvent, (_, _) => clicks++, handledEventsToo: true);

            PointerInput.Click(screen.Window, MiddleOf(screen.Window, screen.FileEntry));

            Assert.Equal(0, clicks);
            Assert.True(screen.File.IsSubMenuOpen);
            Assert.True(screen.Bar.IsOpen);
        }

        [AvaloniaFact]
        public void Click_OnAnotherEntryOfTheMenu_ClosesTheSubmenu()
        {
            var screen = ShowBarWithASubmenuOpen();

            PointerInput.Click(screen.Window, MiddleOf(screen.Window, screen.SaveEntry));

            Assert.False(screen.FileEntry.IsSubMenuOpen);
            Assert.False(DropdownOf(screen.FileEntry).IsOpen);
        }

        // Light dismiss and the close rule both see the press. The dropdown closes once.
        [AvaloniaFact]
        public void PressOutside_TheDropdownOfTheMenuBar_ClosesTheBarOnce()
        {
            var screen = ShowBarWithFileOpen();
            var closes = 0;
            DropdownOf(screen.File).Closed += (_, _) => closes++;
            var card = (Control)DropdownOf(screen.File).Child!;
            var besideTheCard = card.TranslatePoint(new Point(card.Bounds.Width + 20, card.Bounds.Height / 2), screen.Window)!.Value;

            PointerInput.Click(screen.Window, besideTheCard);

            Assert.False(screen.File.IsSubMenuOpen);
            Assert.False(screen.Bar.IsOpen);
            Assert.Equal(1, closes);
        }
    }
}
