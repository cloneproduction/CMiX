// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.VisualTree;
using CMiX.Core.Networking;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views.Dialogs;
using CMiX.Studio.Avalonia.Views.Settings;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Dialogs
{
    // The Preferences window: a strip of three text tabs that follows Preferences.Page, the pages, and a Close button.
    public class DialogPreferencesTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static double Token(string key) => (double)Application.Current!.FindResource(key)!;

        private (Preferences Preferences, DialogPreferences Dialog) Show()
        {
            var preferences = TestServiceProviderFactory.Create().GetRequiredService<Preferences>();
            var dialog = new DialogPreferences { DataContext = preferences };
            windows.Add(new Window { Content = dialog, Width = 1000, Height = 800 }).Show();
            TestServiceProviderFactory.Pump();
            return (preferences, dialog);
        }

        // The dialog in a flyout at the middle of a window, with the options of MenuMain.
        private (Flyout Flyout, DialogPreferences Dialog) ShowInFlyout() =>
            ShowInFlyout(TestServiceProviderFactory.Create());

        private (Flyout Flyout, DialogPreferences Dialog) ShowInFlyout(IServiceProvider provider)
        {
            var dialog = new DialogPreferences { DataContext = provider.GetRequiredService<Preferences>() };
            var flyout = new Flyout
            {
                Content = dialog,
                FlyoutPresenterTheme = (ControlTheme)Application.Current!.FindResource("FlyoutPresenterCard")!
            };
            PopupAnchoring.SetPlace(flyout, PopupPlace.CenterOfWindow);
            PopupClose.SetClosesOnPointerAway(flyout, false);
            PopupClose.SetClosesOnClick(flyout, false);
            var host = new Border();
            FlyoutBase.SetAttachedFlyout(host, flyout);
            windows.Add(new Window { Content = host, Width = 1000, Height = 800 }).Show();
            FlyoutBase.ShowAttachedFlyout(host);
            TestServiceProviderFactory.Pump();
            return (flyout, dialog);
        }

        private static TabControl Pages(DialogPreferences dialog) =>
            dialog.GetVisualDescendants().OfType<TabControl>().Single(control => control.Name == "pages");

        private static List<TabItem> Tabs(DialogPreferences dialog) => Pages(dialog).Items.OfType<TabItem>().ToList();

        private static Button CloseButton(DialogPreferences dialog) =>
            dialog.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "closeButton");

        [AvaloniaFact]
        public void Show_TheDialog_ShowsThreeTabsWithTextHeaders()
        {
            var (_, dialog) = Show();

            var tabs = Tabs(dialog);

            Assert.Equal(new[] { "Interface", "Keymap", "Sync" }, tabs.Select(tab => tab.Header as string));
            var textTheme = (ControlTheme)Application.Current!.FindResource("TabItemText")!;
            Assert.All(tabs, tab => Assert.Same(textTheme, tab.Theme ?? Pages(dialog).ItemContainerTheme));
        }

        [AvaloniaFact]
        public void Pick_ATab_SetsThePage()
        {
            var (preferences, dialog) = Show();

            Tabs(dialog)[2].IsSelected = true;
            TestServiceProviderFactory.Pump();

            Assert.Equal(PreferencesPage.Sync, preferences.Page);
        }

        [AvaloniaFact]
        public void Change_ThePage_SelectsItsTab()
        {
            var (preferences, dialog) = Show();
            Assert.True(Tabs(dialog)[0].IsSelected);

            preferences.Page = PreferencesPage.Keymap;
            TestServiceProviderFactory.Pump();

            Assert.True(Tabs(dialog)[1].IsSelected);
            Assert.Equal(1, Pages(dialog).SelectedIndex);
        }

        [AvaloniaFact]
        public void Show_TheDialog_HasTheSizeOfThePreferencesTokens()
        {
            var (_, dialog) = Show();

            var body = dialog.GetVisualDescendants().OfType<Grid>().Single(grid => grid.Name == "body");

            Assert.Equal(Token("PreferencesWidth"), body.Bounds.Width);
            Assert.Equal(Token("PreferencesHeight"), body.Bounds.Height);
        }

        [AvaloniaFact]
        public void Show_TheDialog_TheStripHasTheWidthOfItsToken()
        {
            var (_, dialog) = Show();

            var strip = Pages(dialog).GetVisualDescendants().OfType<Border>().Single(border => border.Name == "strip");

            Assert.Equal(Token("TabStripWidth"), strip.Bounds.Width);
            Assert.All(Tabs(dialog), tab => Assert.Equal(Token("TabStripWidth"), tab.Bounds.Width));
        }

        [AvaloniaFact]
        public void Click_TheCloseButton_ClosesThePopup()
        {
            var (flyout, dialog) = ShowInFlyout();
            Assert.True(flyout.IsOpen);

            CloseButton(dialog).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            TestServiceProviderFactory.Pump();

            Assert.False(flyout.IsOpen);
        }

        [AvaloniaFact]
        public void Click_AButtonInAPage_KeepsThePopupOpen()
        {
            var (flyout, dialog) = ShowInFlyout();
            var button = new Button { Content = "Connect" };
            Tabs(dialog)[0].Content = button;
            TestServiceProviderFactory.Pump();
            Assert.Same(dialog, button.FindAncestorOfType<DialogPreferences>());

            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            TestServiceProviderFactory.Pump();

            Assert.True(flyout.IsOpen);
        }

        private static ToggleButtonCaptioned KeyHintsToggle(DialogPreferences dialog) =>
            dialog.GetVisualDescendants().OfType<ToggleButtonCaptioned>().Single(toggle => toggle.Name == "showKeyHintsToggle");

        [AvaloniaFact]
        public void Show_TheInterfacePage_HasTheKeyHintsToggleOfTheInterfaceState()
        {
            var (preferences, dialog) = Show();

            var toggle = KeyHintsToggle(dialog);

            Assert.Same(Tabs(dialog)[0], toggle.FindAncestorOfType<TabControl>()!.SelectedItem);
            Assert.True(preferences.Interface.ShowKeyHints);
            Assert.True(toggle.IsChecked);
        }

        [AvaloniaFact]
        public void Click_TheKeyHintsToggle_ChangesTheInterfaceStateAndKeepsThePopupOpen()
        {
            var (flyout, dialog) = ShowInFlyout();
            var preferences = (Preferences)dialog.DataContext!;

            PopupMouse.ClickEntry(KeyHintsToggle(dialog));

            Assert.False(preferences.Interface.ShowKeyHints);
            Assert.True(flyout.IsOpen);
        }

        [AvaloniaFact]
        public void Escape_InTheDialog_ClosesThePopup()
        {
            var (flyout, dialog) = ShowInFlyout();
            var close = CloseButton(dialog);
            Assert.True(close.IsFocused);

            TopLevel.GetTopLevel(close)!.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            TestServiceProviderFactory.Pump();

            Assert.False(flyout.IsOpen);
        }

        // The dialog in a flyout, on the Keymap page.
        private (Flyout Flyout, DialogPreferences Dialog) ShowKeymapInFlyout()
        {
            var (flyout, dialog) = ShowInFlyout();
            ((Preferences)dialog.DataContext!).Page = PreferencesPage.Keymap;
            WindowOf(flyout).Settle();
            return (flyout, dialog);
        }

        private static Window WindowOf(Flyout flyout) => (Window)TopLevel.GetTopLevel(flyout.Target!)!;

        // The first key box of the page. It is in view without a scroll.
        private static TextBoxKeyGesture FirstKeyBox(DialogPreferences dialog) =>
            dialog.GetVisualDescendants().OfType<TextBoxKeyGesture>().First();

        // A left press in the box starts the recording.
        private static void StartRecording(TextBoxKeyGesture box)
        {
            PopupMouse.ClickEntry(box);
            Assert.True(box.IsFocused);
        }

        // A left click in the corner of the window, outside the dialog.
        private static void ClickOutside(Window window)
        {
            var point = new Point(10, 10);
            window.MouseMove(point);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            window.Settle();
        }

        [AvaloniaFact]
        public void Show_TheKeymapPage_HasTheShortcutsOfPreferences()
        {
            var (preferences, dialog) = Show();
            preferences.Page = PreferencesPage.Keymap;
            TestServiceProviderFactory.Pump();

            var view = dialog.GetVisualDescendants().OfType<SettingsShortcut>().Single();

            Assert.Same(preferences.Shortcuts, view.DataContext);
            Assert.Same(Tabs(dialog)[1], view.FindAncestorOfType<TabControl>()!.SelectedItem);
        }

        [AvaloniaFact]
        public void Press_OutsideWhileAKeyRecords_EndsTheRecordingAndKeepsPreferencesOpen()
        {
            var (flyout, dialog) = ShowKeymapInFlyout();
            var box = FirstKeyBox(dialog);
            StartRecording(box);

            ClickOutside(WindowOf(flyout));

            Assert.False(box.IsFocused);
            Assert.True(flyout.IsOpen);

            ClickOutside(WindowOf(flyout));

            Assert.False(flyout.IsOpen);
        }

        [AvaloniaFact]
        public void Escape_AfterARecording_ClosesPreferences()
        {
            var (flyout, dialog) = ShowKeymapInFlyout();
            var box = FirstKeyBox(dialog);
            StartRecording(box);
            TopLevel.GetTopLevel(box)!.KeyPress(Key.R, RawInputModifiers.Control | RawInputModifiers.Shift, PhysicalKey.None, null);
            TestServiceProviderFactory.Pump();
            Assert.False(box.IsFocused);
            Assert.Equal(new KeyGesture(Key.R, KeyModifiers.Control | KeyModifiers.Shift), box.Gesture);

            TopLevel.GetTopLevel(box)!.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            TestServiceProviderFactory.Pump();

            Assert.False(flyout.IsOpen);
        }

        [AvaloniaFact]
        public void Pick_AnEntryOfTheValueMenuOfAKeyBox_KeepsPreferencesOpen()
        {
            var (flyout, dialog) = ShowKeymapInFlyout();
            var box = FirstKeyBox(dialog);
            var entry = (ShortcutEntry)box.DataContext!;
            var original = box.Gesture;
            entry.Gesture = new KeyGesture(Key.R, KeyModifiers.Control | KeyModifiers.Shift);
            TestServiceProviderFactory.Pump();
            var host = TopLevel.GetTopLevel(box)!;
            var point = box.TranslatePoint(new Point(box.Bounds.Width / 2, box.Bounds.Height / 2), host)!.Value;
            host.MouseMove(point);
            host.MouseDown(point, MouseButton.Right);
            host.MouseUp(point, MouseButton.Right);
            TestServiceProviderFactory.Pump();
            var menu = box.ContextMenu!;
            Assert.True(menu.IsOpen);

            PopupMouse.ClickEntry(menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "Reset")));

            Assert.Equal(original, box.Gesture);
            Assert.False(menu.IsOpen);
            Assert.True(flyout.IsOpen);
        }

        [AvaloniaFact]
        public void Click_ResetAll_KeepsPreferencesOpen()
        {
            var (flyout, dialog) = ShowKeymapInFlyout();
            var button = dialog.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "resetAllButton");

            PopupMouse.ClickEntry(button);

            Assert.True(flyout.IsOpen);
        }

        [AvaloniaFact]
        public void Wheel_OverTheGapBetweenTwoKeyBoxes_ScrollsThePage()
        {
            var (_, dialog) = ShowKeymapInFlyout();
            var boxes = dialog.GetVisualDescendants().OfType<TextBoxKeyGesture>().Take(2).ToList();
            var scroller = Pages(dialog).GetVisualDescendants().OfType<ScrollViewer>().First();
            var host = TopLevel.GetTopLevel(boxes[0])!;
            var bottom = boxes[0].TranslatePoint(new Point(boxes[0].Bounds.Width / 2, boxes[0].Bounds.Height), host)!.Value;
            var top = boxes[1].TranslatePoint(new Point(boxes[1].Bounds.Width / 2, 0), host)!.Value;
            var gap = new Point(bottom.X, (bottom.Y + top.Y) / 2);
            Assert.True(top.Y > bottom.Y);

            host.MouseMove(gap);
            host.MouseWheel(gap, new Vector(0, -1));
            TestServiceProviderFactory.Pump();

            Assert.True(scroller.Offset.Y > 0);
        }

        // The dialog in a flyout, on the Sync page.
        private (Flyout Flyout, DialogPreferences Dialog) ShowSyncInFlyout(IServiceProvider provider)
        {
            var (flyout, dialog) = ShowInFlyout(provider);
            ((Preferences)dialog.DataContext!).Page = PreferencesPage.Sync;
            WindowOf(flyout).Settle();
            return (flyout, dialog);
        }

        private static T Named<T>(DialogPreferences dialog, string name) where T : Control =>
            dialog.GetVisualDescendants().OfType<T>().Single(control => control.Name == name);

        // The page scrolls, so the click first brings the button into view.
        private static void ClickInView(Button button)
        {
            button.BringIntoView();
            TestServiceProviderFactory.Pump();
            PopupMouse.ClickEntry(button);
        }

        [AvaloniaFact]
        public void Show_TheSyncPage_HoldsTheStatusAndTheConnectionFieldsOfSync()
        {
            var (preferences, dialog) = Show();
            preferences.Page = PreferencesPage.Sync;
            TestServiceProviderFactory.Pump();

            var status = dialog.GetVisualDescendants().OfType<SettingsSyncStatus>().Single();
            var connection = dialog.GetVisualDescendants().OfType<SettingsSyncConnection>().Single();

            Assert.Same(preferences.Sync, status.DataContext);
            Assert.Same(preferences.Sync, connection.DataContext);
            Assert.Same(Tabs(dialog)[2], connection.FindAncestorOfType<TabControl>()!.SelectedItem);
            Assert.Same(connection, Named<TextBox>(dialog, "portBox").FindAncestorOfType<SettingsSyncConnection>());
        }

        [AvaloniaFact]
        public void Show_TheSyncPage_ThePasswordBoxHasPasswordChar()
        {
            var (preferences, dialog) = Show();
            preferences.Page = PreferencesPage.Sync;
            TestServiceProviderFactory.Pump();

            Assert.Equal('*', Named<TextBox>(dialog, "passwordBox").PasswordChar);
        }

        [AvaloniaFact]
        public void Show_TheSyncPageTheFirstTime_LoadsTheSavedValues()
        {
            var provider = TestServiceProviderFactory.Create();
            provider.GetRequiredService<StudioSettingsFile>().Current.Redis.Port = 7001;
            var preferences = provider.GetRequiredService<Preferences>();
            Assert.Null(preferences.Sync.Port);

            var (_, dialog) = ShowSyncInFlyout(provider);

            Assert.Equal("7001", preferences.Sync.Port);
            Assert.Equal("7001", Named<TextBox>(dialog, "portBox").Text);
        }

        [AvaloniaFact]
        public void Reopen_AfterATypedPort_KeepsThePort()
        {
            var (flyout, dialog) = ShowSyncInFlyout(TestServiceProviderFactory.Create());
            var host = (Control)flyout.Target!;
            Named<TextBox>(dialog, "portBox").Text = "7002";
            CloseButton(dialog).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            TestServiceProviderFactory.Pump();
            Assert.False(flyout.IsOpen);

            FlyoutBase.ShowAttachedFlyout(host);
            TestServiceProviderFactory.Pump();

            Assert.True(flyout.IsOpen);
            Assert.Equal("7002", Named<TextBox>(dialog, "portBox").Text);
        }

        [AvaloniaFact]
        public void Click_Revert_GivesTheSavedValuesBackAndKeepsPreferencesOpen()
        {
            var provider = TestServiceProviderFactory.Create();
            provider.GetRequiredService<StudioSettingsFile>().Current.Redis.Port = 7001;
            var (flyout, dialog) = ShowSyncInFlyout(provider);
            var sync = ((Preferences)dialog.DataContext!).Sync;
            sync.Port = "7002";
            sync.KeyPrefix = "cmix:typed";

            ClickInView(Named<Button>(dialog, "revertButton"));

            Assert.Equal("7001", sync.Port);
            Assert.NotEqual("cmix:typed", sync.KeyPrefix);
            Assert.True(flyout.IsOpen);
        }

        // Port 1 fails at once, so the test reaches no Redis server and no cmix:default key.
        [AvaloniaFact]
        public void Click_Connect_KeepsPreferencesOpen()
        {
            var provider = TestServiceProviderFactory.Create();
            var file = provider.GetRequiredService<StudioSettingsFile>();
            var peer = provider.GetRequiredService<SyncPeer>();
            var (flyout, dialog) = ShowSyncInFlyout(provider);
            var sync = ((Preferences)dialog.DataContext!).Sync;
            sync.Port = "1";
            sync.KeyPrefix = "cmix:test-preferences";

            try
            {
                ClickInView(Named<Button>(dialog, "connectButton"));

                Assert.Equal(string.Empty, sync.ErrorText);
                Assert.Equal(1, file.Load().Redis.Port);
                Assert.True(flyout.IsOpen);
            }
            finally
            {
                peer.Dispose();
                TestServiceProviderFactory.RemoveSettingsFolderOf(file);
            }
        }
    }
}
