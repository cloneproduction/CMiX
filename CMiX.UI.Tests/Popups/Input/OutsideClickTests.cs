using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Popups.Input
{
    // A press outside the open popups only closes them: the control under the pointer gets neither the press nor its release.
    public class OutsideClickTests
    {
        private sealed class Scene
        {
            public Window Window { get; init; } = null!;
            public ToggleButton Toggle { get; init; } = null!;
            public Popup Popup { get; init; } = null!;
            public Button Inside { get; init; } = null!;
            public Button Below { get; init; } = null!;
            public int BelowClicks { get; set; }
            public int InsideClicks { get; set; }
            public int MenuRequests { get; set; }
        }

        // A toggle that opens a popup with a button, and a button far from the popup that counts its clicks and its menu requests.
        private static Scene Show()
        {
            var toggle = new ToggleButton { Content = "Open", Width = 120, HorizontalAlignment = HorizontalAlignment.Left };
            var inside = new Button { Content = "Inside", Width = 100, Height = 30 };
            var popup = new Popup { Child = new Border { Background = Avalonia.Media.Brushes.Gray, Padding = new Thickness(10), Child = inside } };
            TogglePopup.SetToggle(popup, toggle);
            PopupClose.SetClosesOnPointerAway(popup, false);
            var below = new Button { Content = "Below", Width = 200, Height = 40, Margin = new Thickness(600, 300, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            var window = TestWindow.Show(new StackPanel { Children = { toggle, popup, below } }, 1200, 800);

            var screen = new Scene { Window = window, Toggle = toggle, Popup = popup, Inside = inside, Below = below };
            below.Click += (_, _) => screen.BelowClicks++;
            inside.Click += (_, _) => screen.InsideClicks++;
            below.ContextRequested += (_, e) => { screen.MenuRequests++; e.Handled = true; };
            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            return screen;
        }

        [AvaloniaFact]
        public void Click_OutsideAnOpenPopup_ClosesItAndClicksNothingElse()
        {
            var screen = Show();
            Assert.True(screen.Popup.IsOpen);

            PointerInput.Click(screen.Window, PointerInput.CenterOf(screen.Window, screen.Below));

            Assert.False(screen.Popup.IsOpen);
            Assert.False(screen.Toggle.IsChecked);
            Assert.Equal(0, screen.BelowClicks);

            // The popup is closed: the next click reaches the button.
            PointerInput.Click(screen.Window, PointerInput.CenterOf(screen.Window, screen.Below));
            Assert.Equal(1, screen.BelowClicks);
        }

        [AvaloniaFact]
        public void RightClick_OutsideAnOpenPopup_ClosesItAndOpensNoMenu()
        {
            var screen = Show();

            PointerInput.Click(screen.Window, PointerInput.CenterOf(screen.Window, screen.Below), MouseButton.Right);

            Assert.False(screen.Popup.IsOpen);
            Assert.Equal(0, screen.MenuRequests);
        }

        [AvaloniaFact]
        public void Click_InsideAnOpenPopup_ReachesItsButton()
        {
            var screen = Show();

            PointerInput.Click(screen.Window, PointerInput.CenterOf(screen.Window, screen.Inside));

            Assert.Equal(1, screen.InsideClicks);
        }

        [AvaloniaFact]
        public void Click_OnTheToggleOfAnOpenPopup_ClosesItAndLeavesItClosed()
        {
            var screen = Show();

            PointerInput.Click(screen.Window, PointerInput.CenterOf(screen.Window, screen.Toggle));

            Assert.False(screen.Popup.IsOpen);
            Assert.False(screen.Toggle.IsChecked);
        }

        [AvaloniaFact]
        public void Click_OutsideAnOpenContextMenu_ClosesItAndClicksNothingElse()
        {
            var screen = Show();
            screen.Toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            var menu = new ContextMenu { ItemsSource = new[] { new MenuItem { Header = "One" } } };
            screen.Window.MouseMove(new Point(20, 200));
            menu.Open(screen.Toggle);
            Dispatcher.UIThread.RunJobs();
            Assert.True(menu.IsOpen);

            PointerInput.Click(screen.Window, PointerInput.CenterOf(screen.Window, screen.Below));

            Assert.False(menu.IsOpen);
            Assert.Equal(0, screen.BelowClicks);
        }

        // The drop-down of a combo box takes IsOpen from the combo box with a binding of its template. A close by a click outside must
        // keep that binding, so the combo box opens its drop-down again.
        [AvaloniaFact]
        public void Click_AComboBoxAfterAClickOutside_OpensItsDropDownAgain()
        {
            var combo = new ComboBox { ItemsSource = new[] { "One", "Two", "Three" }, Width = 150, HorizontalAlignment = HorizontalAlignment.Left };
            var window = TestWindow.Show(new StackPanel { Children = { combo } }, 800, 600);
            Popup DropDown() => combo.GetVisualDescendants().OfType<Popup>().First(popup => popup.Name == "PART_Popup");
            var outside = new Point(600, 500);

            for (var round = 1; round <= 3; round++)
            {
                PointerInput.Click(window, PointerInput.CenterOf(window, combo));
                Assert.True(DropDown().IsOpen, "open, round " + round);

                PointerInput.Click(window, outside);
                Assert.False(DropDown().IsOpen, "closed, round " + round);
                Assert.False(combo.IsDropDownOpen, "combo closed, round " + round);
            }
        }

        // The list of a combo box has the light dismiss of its popup and the close rule of its place. One press outside closes it once.
        [AvaloniaFact]
        public void Click_OutsideTheListOfAComboBox_ClosesTheListOnce()
        {
            var combo = new ComboBox { ItemsSource = new[] { "One", "Two", "Three" }, Width = 150, HorizontalAlignment = HorizontalAlignment.Left };
            var window = TestWindow.Show(new StackPanel { Children = { combo } }, 800, 600);
            var popup = combo.GetVisualDescendants().OfType<Popup>().First(part => part.Name == "PART_Popup");
            var closed = 0;
            popup.Closed += (_, _) => closed++;
            PointerInput.Click(window, PointerInput.CenterOf(window, combo));
            Assert.True(popup.IsOpen);

            PointerInput.Click(window, new Point(600, 500));

            Assert.False(combo.IsDropDownOpen);
            Assert.Equal(1, closed);
        }

        // The room around the card of the list covers the bottom edge of the toggle. A click there is outside the list and closes it.
        [AvaloniaFact]
        public void Click_TheBottomEdgeOfTheToggleOfAnOpenComboBox_ClosesTheDropDown()
        {
            var combo = new ComboBox { ItemsSource = new[] { "One", "Two", "Three" }, Width = 150, HorizontalAlignment = HorizontalAlignment.Left };
            var window = TestWindow.Show(new StackPanel { Children = { combo } }, 800, 600);
            var bottomEdge = new Point(combo.Bounds.Center.X, combo.Bounds.Bottom - 2);
            PointerInput.Click(window, bottomEdge);
            Assert.True(combo.IsDropDownOpen);

            PointerInput.Click(window, bottomEdge);

            Assert.False(combo.IsDropDownOpen);
        }

        // A press outside closes a flyout as its own Hide does: the toggle that opened it stays checked.
        [AvaloniaFact]
        public void Click_OutsideAFlyoutOfACheckedToggle_LeavesTheToggleAsHideLeavesIt()
        {
            var flyout = new Flyout { Content = new Border { Width = 200, Height = 100, Background = Avalonia.Media.Brushes.Gray } };
            PopupAnchoring.SetPlace(flyout, PopupPlace.UnderButton);
            var toggle = new ToggleButton { Content = "Open", Width = 120, HorizontalAlignment = HorizontalAlignment.Left, Flyout = flyout };
            var window = TestWindow.Show(new StackPanel { Children = { toggle } }, 800, 600);
            PointerInput.Click(window, PointerInput.CenterOf(window, toggle));
            Assert.True(flyout.IsOpen);
            Assert.True(toggle.IsChecked);

            PointerInput.Click(window, new Point(600, 500));

            Assert.False(flyout.IsOpen);
            Assert.True(toggle.IsChecked);
        }

        [AvaloniaFact]
        public void Click_WhileATooltipIsOpen_ReachesTheButton()
        {
            var screen = Show();
            screen.Toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            ToolTip.SetTip(screen.Toggle, "Tip");
            ToolTip.SetIsOpen(screen.Toggle, true);
            Dispatcher.UIThread.RunJobs();

            PointerInput.Click(screen.Window, PointerInput.CenterOf(screen.Window, screen.Below));

            Assert.Equal(1, screen.BelowClicks);
            ToolTip.SetIsOpen(screen.Toggle, false);
        }

        // ---------------------------------------------------------------- a flyout beside the entry of a menu

        // A popup with the entries Add and Rename, and a flyout beside the entry Add, as the Add panel of the tree. The popup is not a context
        // menu: a press that a test raises on the window has the window as its source, and a context menu closes on it.
        private sealed class FlyoutScreen
        {
            public Window Window { get; init; } = null!;
            public Popup Menu { get; init; } = null!;
            public MenuItem AddEntry { get; init; } = null!;
            public MenuItem RenameEntry { get; init; } = null!;
            public Flyout Flyout { get; init; } = null!;
        }

        private static FlyoutScreen ShowFlyoutBesideAnEntry()
        {
            var addEntry = new MenuItem { Header = "Add" };
            var renameEntry = new MenuItem { Header = "Rename" };
            var card = new Border { Width = 200, Background = Avalonia.Media.Brushes.Gray, Child = new StackPanel { Children = { addEntry, renameEntry } } };
            var opener = new Button { Content = "Open", Width = 120, Height = 24, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            var menu = new Popup { Child = card, PlacementTarget = opener, IsLightDismissEnabled = false };
            var window = TestWindow.Show(new Panel { Children = { opener, menu } }, 900, 600);
            PopupAnchoring.Use(menu, PopupPlace.UnderButton, PopupAnchor.Button(opener));
            menu.IsOpen = true;
            Dispatcher.UIThread.RunJobs();

            var flyout = new Flyout { Content = new Border { Width = 300, Height = 400, Background = Avalonia.Media.Brushes.Gray } };
            PopupAnchoring.Use(flyout, PopupPlace.BesideEntry, PopupAnchor.Entry(addEntry, card));
            flyout.ShowAt(addEntry);
            Dispatcher.UIThread.RunJobs();
            return new FlyoutScreen { Window = window, Menu = menu, AddEntry = addEntry, RenameEntry = renameEntry, Flyout = flyout };
        }

        // A press on a popup of the headless platform never reaches the window. In the Studio it reaches the top level of the popup.
        // So the press goes to the window, at the middle of the entry.
        private static void PressOnTheWindow(Window window, Control entry)
        {
            var pointer = PointerInput.NewPointer();
            var at = PointerInput.CenterOf(window, entry);
            PointerInput.Press(window, pointer, at, window);
            PointerInput.Release(window, pointer, at, window);
        }

        [AvaloniaFact]
        public void Press_OnTheEntryThatAFlyoutOpensBeside_KeepsTheFlyoutOpen()
        {
            var screen = ShowFlyoutBesideAnEntry();

            PressOnTheWindow(screen.Window, screen.AddEntry);

            Assert.True(screen.Flyout.IsOpen);
            Assert.True(screen.Menu.IsOpen);
        }

        [AvaloniaFact]
        public void Press_OutsideTheFlyoutAndItsEntry_ClosesTheFlyout()
        {
            var screen = ShowFlyoutBesideAnEntry();

            PressOnTheWindow(screen.Window, screen.RenameEntry);

            Assert.False(screen.Flyout.IsOpen);
            Assert.True(screen.Menu.IsOpen);
        }

        // A flyout uses one popup for each open, so the popup must keep the light dismiss that the flyout gave it.
        [AvaloniaFact]
        public void Close_APopupBesideAnEntry_GivesBackItsLightDismiss()
        {
            var screen = ShowFlyoutBesideAnEntry();
            var popup = ((Control)screen.Flyout.Content!).GetVisualAncestors().OfType<OverlayPopupHost>().Select(host => host.Parent).OfType<Popup>().First();
            Assert.False(popup.IsLightDismissEnabled);

            screen.Flyout.Hide();
            Dispatcher.UIThread.RunJobs();

            Assert.True(popup.IsLightDismissEnabled);
        }

        // ---------------------------------------------------------------- the rename of a name

        private static (Window Window, TextBoxEditable Name, Button Other, Func<int> MenuRequests) ShowName()
        {
            var name = new TextBoxEditable { Text = "Layer", Width = 200, HorizontalAlignment = HorizontalAlignment.Left };
            var other = new Button { Content = "Other", Width = 200, Height = 40, Margin = new Thickness(0, 200, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            var requests = 0;
            other.ContextRequested += (_, e) => { requests++; e.Handled = true; };
            var window = TestWindow.Show(new StackPanel { Children = { name, other } }, 800, 600);
            name.IsEditing = true;
            Dispatcher.UIThread.RunJobs();
            return (window, name, other, () => requests);
        }

        private static TextBox InputOf(TextBoxEditable name) =>
            name.GetVisualDescendants().OfType<TextBox>().First(box => box.IsVisible);

        [AvaloniaFact]
        public void RightClick_OutsideANameThatIsEdited_CancelsTheEditAndOpensNoMenu()
        {
            var (window, name, other, menuRequests) = ShowName();
            InputOf(name).Text = "Typed";

            PointerInput.Click(window, PointerInput.CenterOf(window, other), MouseButton.Right);

            Assert.False(name.IsEditing);
            Assert.Equal("Layer", name.Text);
            Assert.Equal(0, menuRequests());

            // The edit is over: the next right click opens the menu.
            PointerInput.Click(window, PointerInput.CenterOf(window, other), MouseButton.Right);
            Assert.Equal(1, menuRequests());
        }

        [AvaloniaFact]
        public void LeftClick_OutsideANameThatIsEdited_KeepsTheTypedName()
        {
            var (window, name, other, _) = ShowName();
            InputOf(name).Text = "Typed";

            PointerInput.Click(window, PointerInput.CenterOf(window, other));

            Assert.False(name.IsEditing);
            Assert.Equal("Typed", name.Text);
        }
    }
}
