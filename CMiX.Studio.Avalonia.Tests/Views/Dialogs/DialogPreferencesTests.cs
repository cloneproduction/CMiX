// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.VisualTree;
using CMiX.Core.Networking;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Dialogs;
using CMiX.Studio.Avalonia.Views.Networking;
using CMiX.Studio.Avalonia.Views.Settings;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Dialogs
{
    // The pages of Preferences: a strip of three text tabs that follows Preferences.Page. They show in the Preferences window.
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

        // The dialog in the Preferences window, owned by a window.
        private (WindowPreferences Window, DialogPreferences Dialog) ShowInWindow() =>
            ShowInWindow(TestServiceProviderFactory.Create());

        private (WindowPreferences Window, DialogPreferences Dialog) ShowInWindow(IServiceProvider provider)
        {
            var owner = windows.Add(new Window { Width = 1000, Height = 800 });
            owner.Show();
            var window = windows.Add(new WindowPreferences { DataContext = provider.GetRequiredService<Preferences>() });
            window.Show(owner);
            TestServiceProviderFactory.Pump();
            return (window, window.GetVisualDescendants().OfType<DialogPreferences>().Single());
        }

        private static TabControl Pages(DialogPreferences dialog) =>
            dialog.GetVisualDescendants().OfType<TabControl>().Single(control => control.Name == "pages");

        private static List<TabItem> Tabs(DialogPreferences dialog) => Pages(dialog).Items.OfType<TabItem>().ToList();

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
        public void Show_TheDialog_ThePagesHaveTheSizeOfThePreferencesTokens()
        {
            var (_, dialog) = Show();

            var pages = Pages(dialog);

            Assert.Equal(Token("PreferencesWidth"), pages.Bounds.Width);
            Assert.Equal(Token("PreferencesHeight"), pages.Bounds.Height);
        }

        [AvaloniaFact]
        public void Show_TheDialog_TheStripHasTheWidthOfItsToken()
        {
            var (_, dialog) = Show();

            var strip = Pages(dialog).GetVisualDescendants().OfType<Border>().Single(border => border.Name == "strip");

            Assert.Equal(Token("TabStripWidth"), strip.Bounds.Width);
            Assert.All(Tabs(dialog), tab => Assert.Equal(Token("TabStripWidth"), tab.Bounds.Width));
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
        public void Show_TheInterfacePage_HoldsTheKeyHintsToggleInAnOpenCardFooter()
        {
            var (_, dialog) = Show();

            var card = KeyHintsToggle(dialog).FindAncestorOfType<ExpanderIndented>()!;

            Assert.Equal("footerCard", card.Name);
            Assert.Equal("Footer", card.Header);
            Assert.Equal("Show key hints", KeyHintsToggle(dialog).Caption);
            Assert.True(card.IsExpanded);
        }

        [AvaloniaFact]
        public void Click_TheKeyHintsToggle_ChangesTheInterfaceStateAndKeepsPreferencesOpen()
        {
            var (window, dialog) = ShowInWindow();
            var preferences = (Preferences)dialog.DataContext!;

            PopupMouse.ClickEntry(KeyHintsToggle(dialog));

            Assert.False(preferences.Interface.ShowKeyHints);
            Assert.True(window.IsVisible);
        }

        // The dialog in the Preferences window, on the Keymap page.
        private (WindowPreferences Window, DialogPreferences Dialog) ShowKeymapInWindow()
        {
            var (window, dialog) = ShowInWindow();
            ((Preferences)dialog.DataContext!).Page = PreferencesPage.Keymap;
            window.Settle();
            return (window, dialog);
        }

        // The first key box of the page. It is in view without a scroll.
        private static TextBoxKeyGesture FirstKeyBox(DialogPreferences dialog) =>
            dialog.GetVisualDescendants().OfType<TextBoxKeyGesture>().First();

        // A left press in the box starts the recording.
        private static void StartRecording(TextBoxKeyGesture box)
        {
            PopupMouse.ClickEntry(box);
            Assert.True(box.IsFocused);
        }

        // A left click in the padding of the dialog, outside the pages.
        private static void ClickBesideThePages(WindowPreferences window, DialogPreferences dialog)
        {
            var point = dialog.TranslatePoint(new Point(1, 1), window)!.Value;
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
        public void Press_BesideThePagesWhileAKeyRecords_EndsTheRecordingAndKeepsPreferencesOpen()
        {
            var (window, dialog) = ShowKeymapInWindow();
            var box = FirstKeyBox(dialog);
            StartRecording(box);

            ClickBesideThePages(window, dialog);

            Assert.False(box.IsFocused);
            Assert.True(window.IsVisible);

            ClickBesideThePages(window, dialog);

            Assert.True(window.IsVisible);
        }

        [AvaloniaFact]
        public void Escape_AfterARecording_ClosesPreferences()
        {
            var (window, dialog) = ShowKeymapInWindow();
            var box = FirstKeyBox(dialog);
            StartRecording(box);
            window.KeyPress(Key.R, RawInputModifiers.Control | RawInputModifiers.Shift, PhysicalKey.None, null);
            TestServiceProviderFactory.Pump();
            Assert.False(box.IsFocused);
            Assert.Equal(new KeyGesture(Key.R, KeyModifiers.Control | KeyModifiers.Shift), box.Gesture);

            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            TestServiceProviderFactory.Pump();

            Assert.False(window.IsVisible);
        }

        [AvaloniaFact]
        public void Escape_DuringARecording_EndsOnlyTheRecording()
        {
            var (window, dialog) = ShowKeymapInWindow();
            var box = FirstKeyBox(dialog);
            var original = box.Gesture;
            StartRecording(box);

            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            TestServiceProviderFactory.Pump();

            Assert.False(box.IsFocused);
            Assert.Equal(original, box.Gesture);
            Assert.True(window.IsVisible);

            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            TestServiceProviderFactory.Pump();

            Assert.False(window.IsVisible);
        }

        [AvaloniaFact]
        public void Pick_AnEntryOfTheValueMenuOfAKeyBox_KeepsPreferencesOpen()
        {
            var (window, dialog) = ShowKeymapInWindow();
            var box = FirstKeyBox(dialog);
            var entry = (ShortcutEntry)box.DataContext!;
            var original = box.Gesture;
            entry.Gesture = new KeyGesture(Key.R, KeyModifiers.Control | KeyModifiers.Shift);
            TestServiceProviderFactory.Pump();
            var point = box.TranslatePoint(new Point(box.Bounds.Width / 2, box.Bounds.Height / 2), window)!.Value;
            window.MouseMove(point);
            window.MouseDown(point, MouseButton.Right);
            window.MouseUp(point, MouseButton.Right);
            TestServiceProviderFactory.Pump();
            var menu = box.ContextMenu!;
            Assert.True(menu.IsOpen);

            PopupMouse.ClickEntry(menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "Reset")));

            Assert.Equal(original, box.Gesture);
            Assert.False(menu.IsOpen);
            Assert.True(window.IsVisible);
        }

        [AvaloniaFact]
        public void Click_ResetAll_KeepsPreferencesOpen()
        {
            var (window, dialog) = ShowKeymapInWindow();
            var button = dialog.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "resetAllButton");

            PopupMouse.ClickEntry(button);

            Assert.True(window.IsVisible);
        }

        [AvaloniaFact]
        public void Wheel_OverTheGapBetweenTwoKeyBoxes_ScrollsThePage()
        {
            var (window, dialog) = ShowKeymapInWindow();
            var boxes = dialog.GetVisualDescendants().OfType<TextBoxKeyGesture>().Take(2).ToList();
            var scroller = Pages(dialog).GetVisualDescendants().OfType<ScrollViewer>().First();
            var bottom = boxes[0].TranslatePoint(new Point(boxes[0].Bounds.Width / 2, boxes[0].Bounds.Height), window)!.Value;
            var top = boxes[1].TranslatePoint(new Point(boxes[1].Bounds.Width / 2, 0), window)!.Value;
            var gap = new Point(bottom.X, (bottom.Y + top.Y) / 2);
            Assert.True(top.Y > bottom.Y);

            window.MouseMove(gap);
            window.MouseWheel(gap, new Vector(0, -1));
            TestServiceProviderFactory.Pump();

            Assert.True(scroller.Offset.Y > 0);
        }

        // The dialog in the Preferences window, on the Sync page.
        private (WindowPreferences Window, DialogPreferences Dialog) ShowSyncInWindow(IServiceProvider provider)
        {
            var (window, dialog) = ShowInWindow(provider);
            ((Preferences)dialog.DataContext!).Page = PreferencesPage.Sync;
            window.Settle();
            return (window, dialog);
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
        public void Show_TheSyncPage_HoldsTheStatusAndTheConnectionInOpenCards()
        {
            var (preferences, dialog) = Show();
            preferences.Page = PreferencesPage.Sync;
            TestServiceProviderFactory.Pump();

            var status = dialog.GetVisualDescendants().OfType<SettingsSyncStatus>().Single().FindAncestorOfType<ExpanderIndented>()!;
            var connection = dialog.GetVisualDescendants().OfType<SettingsSyncConnection>().Single().FindAncestorOfType<ExpanderIndented>()!;

            Assert.Equal("Status", status.Header);
            Assert.Equal("Connection", connection.Header);
            Assert.True(status.IsExpanded);
            Assert.True(connection.IsExpanded);
        }

        [AvaloniaFact]
        public void Show_TheSyncPage_TheCardsArePaddingPanelInsideThePageAndSpacingItemApart()
        {
            var (preferences, dialog) = Show();
            preferences.Page = PreferencesPage.Sync;
            TestServiceProviderFactory.Pump();

            var page = dialog.GetVisualDescendants().OfType<Control>().Single(c => c.Name == "ContentPanel");
            var status = dialog.GetVisualDescendants().OfType<SettingsSyncStatus>().Single().FindAncestorOfType<ExpanderIndented>()!;
            var connection = dialog.GetVisualDescendants().OfType<SettingsSyncConnection>().Single().FindAncestorOfType<ExpanderIndented>()!;
            var inset = ((Thickness)Application.Current!.FindResource("PaddingPanel")!).Left;

            var statusTopLeft = status.TranslatePoint(new Point(0, 0), page)!.Value;
            var statusBottom = status.TranslatePoint(new Point(0, status.Bounds.Height), page)!.Value.Y;
            var connectionTop = connection.TranslatePoint(new Point(0, 0), page)!.Value.Y;

            Assert.Equal(inset, statusTopLeft.X);
            Assert.Equal(inset, statusTopLeft.Y);
            Assert.Equal(Token("SpacingItem"), connectionTop - statusBottom);
        }

        [AvaloniaFact]
        public void Show_TheKeymapPage_ShowsOneOpenCardPerScopeUnderResetAll()
        {
            var (preferences, dialog) = Show();
            preferences.Page = PreferencesPage.Keymap;
            TestServiceProviderFactory.Pump();

            var view = dialog.GetVisualDescendants().OfType<SettingsShortcut>().Single();
            var cards = view.GetVisualDescendants().OfType<ExpanderIndented>().ToList();
            var resetAll = Named<Button>(dialog, "resetAllButton");

            Assert.Equal(preferences.Shortcuts.Scopes.Count, cards.Count);
            Assert.All(cards, card => Assert.True(card.IsExpanded));
            var resetBottom = resetAll.TranslatePoint(new Point(0, resetAll.Bounds.Height), view)!.Value.Y;
            Assert.True(cards[0].TranslatePoint(new Point(0, 0), view)!.Value.Y > resetBottom);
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

            var (_, dialog) = ShowSyncInWindow(provider);

            Assert.Equal("7001", preferences.Sync.Port);
            Assert.Equal("7001", Named<TextBox>(dialog, "portBox").Text);
        }

        [AvaloniaFact]
        public void Reopen_AfterATypedPort_KeepsThePort()
        {
            var provider = TestServiceProviderFactory.Create();
            var (window, dialog) = ShowSyncInWindow(provider);
            Named<TextBox>(dialog, "portBox").Text = "7002";
            window.Close();
            TestServiceProviderFactory.Pump();
            Assert.False(window.IsVisible);

            var (_, reopened) = ShowInWindow(provider);

            Assert.Equal(PreferencesPage.Sync, ((Preferences)reopened.DataContext!).Page);
            Assert.Equal("7002", Named<TextBox>(reopened, "portBox").Text);
        }

        [AvaloniaFact]
        public void Click_Revert_GivesTheSavedValuesBackAndKeepsPreferencesOpen()
        {
            var provider = TestServiceProviderFactory.Create();
            provider.GetRequiredService<StudioSettingsFile>().Current.Redis.Port = 7001;
            var (window, dialog) = ShowSyncInWindow(provider);
            var sync = ((Preferences)dialog.DataContext!).Sync;
            sync.Port = "7002";
            sync.KeyPrefix = "cmix:typed";

            ClickInView(Named<Button>(dialog, "revertButton"));

            Assert.Equal("7001", sync.Port);
            Assert.NotEqual("cmix:typed", sync.KeyPrefix);
            Assert.True(window.IsVisible);
        }

        // Port 1 fails at once, so the test reaches no Redis server and no cmix:default key.
        [AvaloniaFact]
        public void Click_Connect_KeepsPreferencesOpen()
        {
            var provider = TestServiceProviderFactory.Create();
            var file = provider.GetRequiredService<StudioSettingsFile>();
            var peer = provider.GetRequiredService<SyncPeer>();
            var (window, dialog) = ShowSyncInWindow(provider);
            var sync = ((Preferences)dialog.DataContext!).Sync;
            sync.Port = "1";
            sync.KeyPrefix = "cmix:test-preferences";

            try
            {
                ClickInView(Named<Button>(dialog, "connectButton"));

                Assert.Equal(string.Empty, sync.ErrorText);
                Assert.Equal(1, file.Load().Redis.Port);
                Assert.True(window.IsVisible);
            }
            finally
            {
                peer.Dispose();
                TestServiceProviderFactory.RemoveSettingsFolderOf(file);
            }
        }
    }
}
