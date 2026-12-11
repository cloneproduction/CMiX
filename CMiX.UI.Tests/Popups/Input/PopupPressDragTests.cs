// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Popups.Input;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Popups.Input
{
    // A press opens a popup, a drag to an entry and the release pick the entry. A click without a drag keeps the popup open.
    public class PopupPressDragTests
    {
        private static Point Center(Window window, Control control)
        {
            var screen = control.PointToScreen(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2));
            return window.PointToClient(screen);
        }

        private static void Drag(Window window, Point to)
        {
            window.MouseMove(to, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            TestWindow.Render();
            window.MouseMove(to, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
        }

        private static (Window, ComboBox) ShowCombo()
        {
            var combo = new ComboBox { Width = 200, Height = 24, ItemsSource = new[] { "A", "B", "C" }, SelectedIndex = 0 };
            var window = TestWindow.Show(combo, 400, 300);
            return (window, combo);
        }

        private static ComboBoxItem Entry(ComboBox combo, int index) => (ComboBoxItem)combo.ContainerFromIndex(index)!;

        [AvaloniaFact]
        public void ComboBox_PressDragRelease_SelectsTheEntryAndCloses()
        {
            var (window, combo) = ShowCombo();
            var start = Center(window, combo);

            window.MouseMove(start);
            window.MouseDown(start, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            TestWindow.Render();
            Assert.True(combo.IsDropDownOpen);

            var target = Center(window, Entry(combo, 2));
            Drag(window, target);
            Assert.Contains("highlighted", Entry(combo, 2).Classes);

            window.MouseUp(target, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, combo.SelectedIndex);
            Assert.False(combo.IsDropDownOpen);
        }

        [AvaloniaFact]
        public void ComboBox_PressWheelRelease_SelectsTheScrolledEntry()
        {
            var items = Enumerable.Range(0, 30).Select(i => $"Item {i}").ToArray();
            var combo = new ComboBox { Width = 200, Height = 24, ItemsSource = items, SelectedIndex = 0, MaxDropDownHeight = 80 };
            // The list opens under the box. The headless window gets the release only inside its own area, so it holds the list.
            var window = TestWindow.Show(combo, 400, 600);
            var start = Center(window, combo);

            window.MouseMove(start);
            window.MouseDown(start, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            TestWindow.Render();
            Assert.True(combo.IsDropDownOpen);

            var scroll = Entry(combo, 0).FindAncestorOfType<ScrollViewer>()!;
            var hiddenFrom = scroll.Offset.Y + scroll.Viewport.Height;
            var over = Center(window, scroll);

            PointerInput.Wheel(window, over, new Vector(0, -3), RawInputModifiers.LeftMouseButton);
            TestWindow.Render();
            Assert.True(scroll.Offset.Y > 0);

            var target = Enumerable.Range(0, items.Length)
                .Select(i => combo.ContainerFromIndex(i))
                .OfType<ComboBoxItem>()
                .First(entry => entry.Bounds.Top >= hiddenFrom && entry.Bounds.Bottom <= scroll.Offset.Y + scroll.Viewport.Height);
            var index = combo.IndexFromContainer(target);
            var at = Center(window, target);

            window.MouseUp(at, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(index, combo.SelectedIndex);
            Assert.False(combo.IsDropDownOpen);
        }

        [AvaloniaFact]
        public void Opens_True_PutsAButtonInClickModePress()
        {
            var button = new Button();

            PopupPressDrag.SetOpens(button, true);

            Assert.Equal(ClickMode.Press, button.ClickMode);
        }

        [AvaloniaFact]
        public void Opens_False_GivesTheDefaultClickModeBack()
        {
            var button = new ToggleButton();
            PopupPressDrag.SetOpens(button, true);

            PopupPressDrag.SetOpens(button, false);

            Assert.Equal(ClickMode.Release, button.ClickMode);
        }

        [AvaloniaFact]
        public void Flyout_OnAButton_SetsOpens()
        {
            var button = new Button { Flyout = new MenuFlyout() };

            Assert.True(PopupPressDrag.GetOpens(button));
            Assert.Equal(ClickMode.Press, button.ClickMode);
        }

        [AvaloniaFact]
        public void ComboBox_TheToggleOfItsTheme_HasOpens()
        {
            var (_, combo) = ShowCombo();

            var toggle = combo.GetVisualDescendants().OfType<ToggleButton>().First();

            Assert.True(PopupPressDrag.GetOpens(toggle));
            Assert.Equal(ClickMode.Press, toggle.ClickMode);
        }

        [AvaloniaFact]
        public void ComboBox_ClickWithoutDrag_KeepsThePopupOpen()
        {
            var (window, combo) = ShowCombo();

            PointerInput.Click(window, Center(window, combo));

            Assert.True(combo.IsDropDownOpen);
            Assert.Equal(0, combo.SelectedIndex);
        }

        [AvaloniaFact]
        public void ButtonFlyout_PressDragRelease_RunsTheMenuEntry()
        {
            var runs = 0;
            var entry = new MenuItem { Header = "Run", Command = new RelayCommand(() => runs++) };
            var flyout = new MenuFlyout { Items = { new MenuItem { Header = "Other" }, entry } };
            var button = new Button { Width = 100, Height = 24, Content = "Open", Flyout = flyout };
            var window = TestWindow.Show(button, 400, 300);
            var start = Center(window, button);

            window.MouseMove(start);
            window.MouseDown(start, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            TestWindow.Render();
            Assert.True(flyout.IsOpen);

            var target = Center(window, entry);
            Drag(window, target);
            window.MouseUp(target, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, runs);
            Assert.False(flyout.IsOpen);
        }

        private static (Window, ToggleButton, Popup, Button) ShowTogglePopup(Action run)
        {
            var entry = new Button { Content = "Run", Command = new RelayCommand(run), Theme = Tokens.Theme("ButtonItem") };
            var other = new Button { Content = "Other", Theme = Tokens.Theme("ButtonItem") };
            var toggle = new ToggleButton { Width = 100, Height = 24, Content = "Add" };
            var popup = new Popup { Placement = PlacementMode.Bottom, Child = new StackPanel { Children = { other, entry } } };
            TogglePopup.SetToggle(popup, toggle);
            var window = TestWindow.Show(new Panel { Children = { toggle, popup } }, 400, 300);
            return (window, toggle, popup, entry);
        }

        [AvaloniaFact]
        public void TogglePopup_PressDragRelease_RunsTheButtonAndCloses()
        {
            var runs = 0;
            var (window, toggle, popup, entry) = ShowTogglePopup(() => runs++);
            var start = Center(window, toggle);

            window.MouseMove(start);
            window.MouseDown(start, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            TestWindow.Render();
            Assert.True(popup.IsOpen);

            var target = Center(window, entry);
            Drag(window, target);
            window.MouseUp(target, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, runs);
            Assert.False(popup.IsOpen);
            Assert.False(toggle.IsChecked);
        }

        [AvaloniaFact]
        public void TogglePopup_ClickOnAButton_RunsTheButtonAndCloses()
        {
            var runs = 0;
            var (_, toggle, popup, entry) = ShowTogglePopup(() => runs++);
            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            TestWindow.Render();
            Assert.True(popup.IsOpen);

            var host = TopLevel.GetTopLevel(entry)!;
            var at = entry.TranslatePoint(new Point(entry.Bounds.Width / 2, entry.Bounds.Height / 2), host)!.Value;
            host.MouseMove(at);
            host.MouseDown(at, MouseButton.Left);
            host.MouseUp(at, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, runs);
            Assert.False(popup.IsOpen);
            Assert.False(toggle.IsChecked);
        }

        // The entries of ListGroupedSearch are ContentControlEntry. The release raises PickEvent on the entry, and the list picks its item.
        [AvaloniaFact]
        public void ListGroupedSearch_PressDragRelease_PicksTheItem()
        {
            var items = new[] { new PickerItem("Blur", "Blur"), new PickerItem("Tint", "Tint"), new PickerItem("Wave", "Wave") };
            var list = new ListGroupedSearch { Width = 200, Groups = new[] { new PickerGroup("Filter", items) } };
            var picks = new List<PickerItem>();
            list.Picked += (_, e) => picks.Add(e.Item);
            var toggle = new ToggleButton { Width = 100, Height = 24, Content = "Add" };
            var popup = new Popup { Placement = PlacementMode.Bottom, Child = list };
            TogglePopup.SetToggle(popup, toggle);
            var window = TestWindow.Show(new Panel { Children = { toggle, popup } }, 400, 400);
            var start = Center(window, toggle);

            window.MouseMove(start);
            window.MouseDown(start, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            TestWindow.Render();
            Assert.True(popup.IsOpen);

            var entry = list.EntryOf(items[2])!;
            Assert.True(PopupPressDrag.GetIsEntry(entry));
            var target = Center(window, entry);
            Drag(window, target);
            window.MouseUp(target, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new[] { items[2] }, picks);
        }

        [AvaloniaFact]
        public void TogglePopup_PressDragReleaseOnATrailingControl_RunsNothingAndKeepsThePopupOpen()
        {
            var entryRuns = 0;
            var trailingRuns = 0;
            var trailing = new Button { Content = "-", Command = new RelayCommand(() => trailingRuns++) };
            trailing.Classes.Add(PopupPressDrag.TrailingClass);
            DockPanel.SetDock(trailing, Dock.Right);
            var entry = new Button
            {
                Command = new RelayCommand(() => entryRuns++),
                Theme = Tokens.Theme("ButtonItem"),
                Content = new DockPanel { Children = { trailing, new TextBlock { Text = "Run" } } },
            };
            var toggle = new ToggleButton { Width = 100, Height = 24, Content = "Add" };
            var popup = new Popup { Placement = PlacementMode.Bottom, Child = new StackPanel { Width = 200, Children = { entry } } };
            TogglePopup.SetToggle(popup, toggle);
            var window = TestWindow.Show(new Panel { Children = { toggle, popup } }, 400, 300);
            var start = Center(window, toggle);

            window.MouseMove(start);
            window.MouseDown(start, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            TestWindow.Render();
            Assert.True(popup.IsOpen);

            var target = Center(window, trailing);
            Drag(window, target);
            Assert.DoesNotContain("highlighted", entry.Classes);
            window.MouseUp(target, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(0, entryRuns);
            Assert.Equal(0, trailingRuns);
            Assert.True(popup.IsOpen);
        }

        [AvaloniaFact]
        public void ContextMenu_RightPressDragRelease_RunsTheEntryOnce()
        {
            var runs = 0;
            var entry = new MenuItem { Header = "Run", Command = new RelayCommand(() => runs++) };
            var menu = new ContextMenu { Items = { new MenuItem { Header = "Other" }, entry } };
            var target = new Border { Width = 200, Height = 100, Background = Avalonia.Media.Brushes.Gray, ContextMenu = menu };
            var window = TestWindow.Show(target, 400, 300);
            var start = Center(window, target);

            window.MouseMove(start);
            window.MouseDown(start, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();
            TestWindow.Render();
            Assert.True(menu.IsOpen);

            var to = Center(window, entry);
            window.MouseMove(to, RawInputModifiers.RightMouseButton);
            Dispatcher.UIThread.RunJobs();
            TestWindow.Render();
            window.MouseMove(to, RawInputModifiers.RightMouseButton);
            Dispatcher.UIThread.RunJobs();
            window.MouseUp(to, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, runs);
            Assert.False(menu.IsOpen);
        }

        [AvaloniaFact]
        public void ContextMenu_RightClickWithoutDrag_OpensTheMenuOnceAndKeepsItOpen()
        {
            var menu = new ContextMenu { Items = { new MenuItem { Header = "Run" } } };
            var target = new Border { Width = 200, Height = 100, Background = Avalonia.Media.Brushes.Gray, ContextMenu = menu };
            var window = TestWindow.Show(target, 400, 300);
            var opens = 0;
            menu.Opened += (_, _) => opens++;

            PointerInput.Click(window, Center(window, target), MouseButton.Right);

            Assert.True(menu.IsOpen);
            Assert.Equal(1, opens);
        }
    }
}
