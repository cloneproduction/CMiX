// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Styling;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Dialogs;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.Studio.Avalonia.Views.Shell.Settings;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Paths;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Language;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Dialogs;

// The pages of Preferences: a strip of four text tabs that follows Preferences.Page. They show in the Preferences window.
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
    public void Show_TheDialog_ShowsFourTabsWithTextHeaders()
    {
        var (_, dialog) = Show();

        var tabs = Tabs(dialog);

        Assert.Equal(["Interface", "Save & Load", "Keymap", "Sync"], tabs.Select(tab => tab.Header as string));
        var textTheme = (ControlTheme)Application.Current!.FindResource("TabItemText")!;
        Assert.All(tabs, tab => Assert.Same(textTheme, tab.Theme ?? Pages(dialog).ItemContainerTheme));
    }

    [AvaloniaFact]
    public void Pick_ATab_SetsThePage()
    {
        var (preferences, dialog) = Show();

        Tabs(dialog)[3].IsSelected = true;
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

        Assert.True(Tabs(dialog)[2].IsSelected);
        Assert.Equal(2, Pages(dialog).SelectedIndex);
    }

    [AvaloniaFact]
    public void Show_TheDialogInItsWindow_ThePagesHaveTheFirstSizeOfPreferences()
    {
        var (_, dialog) = ShowInWindow();

        var pages = Pages(dialog);

        Assert.Equal(Token("WindowPreferencesWidth"), pages.Bounds.Width);
        Assert.Equal(Token("WindowPreferencesHeight"), pages.Bounds.Height);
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

    [AvaloniaFact]
    public void Click_TheStartPageToggle_ChangesTheInterfaceState()
    {
        var (_, dialog) = ShowInWindow();
        var preferences = (Preferences)dialog.DataContext!;
        var toggle = Named<ToggleButtonCaptioned>(dialog, "showStartPageToggle");
        Assert.Equal("startPageCard", toggle.FindAncestorOfType<ExpanderIndented>()!.Name);
        Assert.True(toggle.IsChecked);

        PopupMouse.ClickEntry(toggle);
        Assert.False(preferences.Interface.ShowStartPage);

        PopupMouse.ClickEntry(toggle);
        Assert.True(preferences.Interface.ShowStartPage);
    }

    // The dialog in the Preferences window, on the Interface page, and the list of the projects folder.
    private (StartPageState StartPage, DialogPreferences Dialog, ComboBox List) ShowProjectsFolderInWindow()
    {
        var (_, dialog) = ShowInWindow();
        return (((Preferences)dialog.DataContext!).StartPage, dialog, Named<ComboBox>(dialog, "pathComboBox"));
    }

    private static void ChooseProjectsFolder(DialogPreferences dialog, string folder)
    {
        Named<ComboBoxPath>(dialog, "projectsFolderPath").ChoosePath(folder);
        TestServiceProviderFactory.Pump();
    }

    private static string NameOfThePick(ComboBox list) => ((ProjectsFolderChoice)list.SelectedItem!).Name;

    [AvaloniaFact]
    public void Show_TheInterfacePage_HoldsTheProjectsFolderUnderTheStartPageToggle()
    {
        var (startPage, dialog, list) = ShowProjectsFolderInWindow();

        var view = dialog.GetVisualDescendants().OfType<SettingsStartPage>().Single();
        var toggle = Named<ToggleButtonCaptioned>(dialog, "showStartPageToggle");

        Assert.Same(startPage, view.DataContext);
        Assert.Equal("startPageCard", view.FindAncestorOfType<ExpanderIndented>()!.Name);
        Assert.True(view.TranslatePoint(new Point(0, 0), dialog)!.Value.Y > toggle.TranslatePoint(new Point(0, 0), dialog)!.Value.Y);
        Assert.Equal("None", NameOfThePick(list));
    }

    [AvaloniaFact]
    public void ChoosePath_TwoProjectsFolders_SetsAndSelectsEachFolder()
    {
        using var temp = TempFolder.Create("preferences");
        var (startPage, dialog, list) = ShowProjectsFolderInWindow();

        foreach (var folder in new[] { temp.Folder("first"), temp.Folder("second") })
        {
            ChooseProjectsFolder(dialog, folder);

            Assert.Equal(folder, startPage.ProjectsFolder);
            Assert.Equal(2, list.ItemCount);
            Assert.Equal(folder, NameOfThePick(list));
        }
    }

    [AvaloniaFact]
    public void Pick_NoneThenTheProjectsFolder_ChangesTheFolderEachTime()
    {
        using var temp = TempFolder.Create("preferences");
        var (startPage, dialog, list) = ShowProjectsFolderInWindow();
        ChooseProjectsFolder(dialog, temp.Path);

        list.SelectedIndex = 0;
        TestServiceProviderFactory.Pump();
        Assert.Equal("", startPage.ProjectsFolder);
        Assert.Equal("None", NameOfThePick(list));

        list.SelectedIndex = 1;
        TestServiceProviderFactory.Pump();
        Assert.Equal(temp.Path, startPage.ProjectsFolder);
        Assert.Equal(temp.Path, NameOfThePick(list));
    }

    [AvaloniaFact]
    public void Reset_TheProjectsFolder_EmptiesIt()
    {
        using var temp = TempFolder.Create("preferences");
        var (startPage, dialog, list) = ShowProjectsFolderInWindow();
        var selector = Named<ComboBoxPath>(dialog, "projectsFolderPath");
        ChooseProjectsFolder(dialog, temp.Path);
        Assert.Equal(temp.Path, selector.SelectedPath);

        MenuEntries.Click(MenuEntries.ById(ContextMenuRequest.Open(selector)!.Items, "value.reset"));
        TestServiceProviderFactory.Pump();

        Assert.Equal("", startPage.ProjectsFolder);
        Assert.Equal("None", NameOfThePick(list));
    }

    [AvaloniaFact]
    public void Drop_AFolderOnTheProjectsFolder_SetsAndSelectsTheFolder()
    {
        using var temp = TempFolder.Create("preferences");
        var (startPage, dialog, list) = ShowProjectsFolderInWindow();
        var window = (Window)TopLevel.GetTopLevel(dialog)!;
        var data = FakeStorageItem.Drag(window, temp.Path);
        var point = PopupMouse.PointOf(window, list);

        window.DragDrop(point, RawDragEventType.DragEnter, data, DragDropEffects.Copy);
        window.DragDrop(point, RawDragEventType.Drop, data, DragDropEffects.Copy);
        TestServiceProviderFactory.Pump();

        Assert.Equal(temp.Path, startPage.ProjectsFolder);
        Assert.Equal(temp.Path, NameOfThePick(list));
    }

    private static ToggleButtonCaptioned RenderListToggle(DialogPreferences dialog) =>
        dialog.GetVisualDescendants().OfType<ToggleButtonCaptioned>().Single(toggle => toggle.Name == "logRenderListToggle");

    [AvaloniaFact]
    public void Show_TheInterfacePage_HoldsTheRenderListToggleOffInAnOpenCardLog()
    {
        var (preferences, dialog) = Show();

        var toggle = RenderListToggle(dialog);
        var card = toggle.FindAncestorOfType<ExpanderIndented>()!;

        Assert.Equal("logCard", card.Name);
        Assert.Equal("Log", card.Header);
        Assert.Equal("Write the render list to the Log", toggle.Caption);
        Assert.True(card.IsExpanded);
        Assert.False(preferences.Interface.LogRenderList);
        Assert.False(toggle.IsChecked);
    }

    [AvaloniaFact]
    public void Click_TheRenderListToggle_ChangesTheInterfaceState()
    {
        var (_, dialog) = ShowInWindow();
        var preferences = (Preferences)dialog.DataContext!;

        PopupMouse.ClickEntry(RenderListToggle(dialog));
        Assert.True(preferences.Interface.LogRenderList);

        PopupMouse.ClickEntry(RenderListToggle(dialog));
        Assert.False(preferences.Interface.LogRenderList);
    }

    // The dialog in the Preferences window, on the Save & Load page.
    private (AutoSaveState AutoSave, DialogPreferences Dialog) ShowSaveLoadInWindow()
    {
        var (window, dialog) = ShowInWindow();
        var preferences = (Preferences)dialog.DataContext!;
        preferences.Page = PreferencesPage.SaveLoad;
        window.Settle();
        return (preferences.AutoSave, dialog);
    }

    [AvaloniaFact]
    public void Show_TheSaveLoadPage_IsTheSecondTabWithAnOpenCardAutoSave()
    {
        var (autoSave, dialog) = ShowSaveLoadInWindow();

        var view = dialog.GetVisualDescendants().OfType<SettingsAutoSave>().Single();
        var card = view.FindAncestorOfType<ExpanderIndented>()!;

        Assert.True(Tabs(dialog)[1].IsSelected);
        Assert.Same(autoSave, view.DataContext);
        Assert.Equal("autoSaveCard", card.Name);
        Assert.Equal("Auto Save", card.Header);
        Assert.True(card.IsExpanded);
    }

    [AvaloniaFact]
    public void Click_TheAutoSaveToggle_ChangesIsEnabled()
    {
        var (autoSave, dialog) = ShowSaveLoadInWindow();
        var toggle = Named<ToggleButtonCaptioned>(dialog, "autoSaveToggle");
        Assert.True(toggle.IsChecked);

        PopupMouse.ClickEntry(toggle);
        Assert.False(autoSave.IsEnabled);

        PopupMouse.ClickEntry(toggle);
        Assert.True(autoSave.IsEnabled);
    }

    [AvaloniaFact]
    public void Change_TheMinutesEditor_ChangesTheMinutesInTheLimits()
    {
        var (autoSave, dialog) = ShowSaveLoadInWindow();
        var editor = Named<DragValueInteger>(dialog, "minutesValue");
        Assert.Equal(autoSave.Minutes, editor.Value);
        Assert.Equal(AutoSaveState.MinMinutes, editor.Minimum);
        Assert.Equal(AutoSaveState.MaxMinutes, editor.Maximum);

        editor.Value = 7;
        Assert.Equal(7, autoSave.Minutes);

        autoSave.Minutes = 9;
        Assert.Equal(9, editor.Value);
    }

    [AvaloniaFact]
    public void ChoosePath_TwoFolders_SetsAndSelectsEachFolder()
    {
        using var temp = TempFolder.Create("preferences");
        var (autoSave, dialog) = ShowSaveLoadInWindow();
        var selector = Named<ComboBoxPath>(dialog, "folderPath");
        var list = Named<ComboBox>(dialog, "pathComboBox");
        Assert.Equal("Windows Temp", ((AutoSaveFolderChoice)list.SelectedItem!).Name);

        foreach (var folder in new[] { temp.Folder("first"), temp.Folder("second") })
        {
            selector.ChoosePath(folder);
            TestServiceProviderFactory.Pump();

            Assert.Equal(folder, autoSave.Folder);
            Assert.Equal(2, list.ItemCount);
            Assert.Equal(folder, ((AutoSaveFolderChoice)list.SelectedItem!).Name);
        }
    }

    [AvaloniaFact]
    public void Reset_TheMinutesAndTheFolder_BringsBackTheDefaults()
    {
        using var temp = TempFolder.Create("preferences");
        var (autoSave, dialog) = ShowSaveLoadInWindow();
        var defaults = new AutoSaveSettings();
        var selector = Named<ComboBoxPath>(dialog, "folderPath");
        autoSave.Minutes = defaults.Minutes + 3;
        selector.ChoosePath(temp.Path);
        TestServiceProviderFactory.Pump();
        Assert.Equal(temp.Path, selector.SelectedPath);

        MenuEntries.Click(MenuEntries.ById(ContextMenuRequest.Open(Named<DragValueInteger>(dialog, "minutesValue"))!.Items, "value.reset"));
        MenuEntries.Click(MenuEntries.ById(ContextMenuRequest.Open(selector)!.Items, "value.reset"));

        Assert.Equal(defaults.Minutes, autoSave.Minutes);
        Assert.Equal(defaults.Folder, autoSave.Folder);
        Assert.Equal("Windows Temp", ((AutoSaveFolderChoice)Named<ComboBox>(dialog, "pathComboBox").SelectedItem!).Name);
    }

    [AvaloniaFact]
    public void Drop_AFolderOnTheFolderSelector_SetsAndSelectsTheFolder()
    {
        using var temp = TempFolder.Create("preferences");
        var (autoSave, dialog) = ShowSaveLoadInWindow();
        var list = Named<ComboBox>(dialog, "pathComboBox");
        var window = (Window)TopLevel.GetTopLevel(dialog)!;
        var data = FakeStorageItem.Drag(window, temp.Path);
        var point = PopupMouse.PointOf(window, list);

        window.DragDrop(point, RawDragEventType.DragEnter, data, DragDropEffects.Copy);
        window.DragDrop(point, RawDragEventType.Drop, data, DragDropEffects.Copy);
        TestServiceProviderFactory.Pump();

        Assert.Equal(temp.Path, autoSave.Folder);
        Assert.Equal(temp.Path, ((AutoSaveFolderChoice)list.SelectedItem!).Name);
    }

    [AvaloniaFact]
    public void Pick_WindowsTempThenTheFolder_ChangesTheFolderEachTime()
    {
        using var temp = TempFolder.Create("preferences");
        var (autoSave, dialog) = ShowSaveLoadInWindow();
        var list = Named<ComboBox>(dialog, "pathComboBox");
        Named<ComboBoxPath>(dialog, "folderPath").ChoosePath(temp.Path);
        TestServiceProviderFactory.Pump();

        for (var pick = 0; pick < 2; pick++)
        {
            list.SelectedIndex = 0;
            TestServiceProviderFactory.Pump();
            Assert.Equal("", autoSave.Folder);
            Assert.Equal("Windows Temp", ((AutoSaveFolderChoice)list.SelectedItem!).Name);

            list.SelectedIndex = 1;
            TestServiceProviderFactory.Pump();
            Assert.Equal(temp.Path, autoSave.Folder);
            Assert.Equal(temp.Path, ((AutoSaveFolderChoice)list.SelectedItem!).Name);
        }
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

    // A left click in the padding of the window, outside the pages.
    private static void ClickBesideThePages(WindowPreferences window, DialogPreferences dialog)
    {
        var point = dialog.TranslatePoint(new Point(-1, -1), window)!.Value;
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
        Assert.Same(Tabs(dialog)[2], view.FindAncestorOfType<TabControl>()!.SelectedItem);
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
    public void Wheel_OverTheGapBetweenTwoKeyBoxes_ScrollsTheLists()
    {
        var (window, dialog) = ShowKeymapInWindow();
        var boxes = dialog.GetVisualDescendants().OfType<TextBoxKeyGesture>().Take(2).ToList();
        var scroller = Named<ScrollViewer>(dialog, "listScroller");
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
        Assert.Same(Tabs(dialog)[3], connection.FindAncestorOfType<TabControl>()!.SelectedItem);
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
    public void Show_TheKeymapPage_ShowsOneCardPerScopeOfThePlaceUnderResetAll()
    {
        var (preferences, dialog) = Show();
        preferences.Page = PreferencesPage.Keymap;
        TestServiceProviderFactory.Pump();

        var view = dialog.GetVisualDescendants().OfType<SettingsShortcut>().Single();
        var cards = view.GetVisualDescendants().OfType<ExpanderIndented>().Where(card => card.DataContext is ShortcutScope).ToList();
        var resetAll = Named<Button>(dialog, "resetAllButton");

        Assert.Equal(preferences.Shortcuts.Keyboard.Place.Columns.Sum(column => column.Scopes.Count), cards.Count);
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

    // The first use of Preferences reads the settings file, so the port is set after it.
    private static Preferences PreferencesWithPort7001(IServiceProvider provider)
    {
        var preferences = provider.GetRequiredService<Preferences>();
        provider.GetRequiredService<SettingsFile<ConnectionSettings>>().Current.Redis.Port = 7001;
        return preferences;
    }

    [AvaloniaFact]
    public void Show_TheSyncPageTheFirstTime_LoadsTheSavedValues()
    {
        var provider = TestServiceProviderFactory.Create();
        var preferences = PreferencesWithPort7001(provider);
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
        PreferencesWithPort7001(provider);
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
        var file = provider.GetRequiredService<SettingsFile<ConnectionSettings>>();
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

    // Opens the list of the languages and clicks the entry, as the user does.
    private static void PickLanguage(DialogPreferences dialog, string name)
    {
        var box = Named<ComboBoxCaptioned>(dialog, "languageComboBox").GetVisualDescendants().OfType<ComboBox>().Single();
        box.IsDropDownOpen = true;
        TestServiceProviderFactory.Pump();
        var entry = box.GetRealizedContainers().OfType<ComboBoxItem>().Single(item => VisibleTexts.Of(item).Contains(name));
        PopupMouse.ClickEntry(entry);
        TestServiceProviderFactory.Pump();
    }

    // The keys in a key box, and the names of the drawn keys with their marks.
    private static HashSet<string> KeysOn(Window window)
    {
        var drawn = window.GetVisualDescendants().OfType<PanelShortcutKeyboard>()
            .SelectMany(keyboard => keyboard.GetVisualDescendants().OfType<TextBlock>())
            .Where(text => !text.Classes.Contains("name"))
            .Select(text => text.Text!);
        return window.GetVisualDescendants().OfType<TextBoxKeyGesture>().SelectMany(VisibleTexts.Of).Concat(drawn).ToHashSet();
    }

    // The texts of the window on each page. A key is not a word.
    private static Dictionary<PreferencesPage, List<string>> TextsOfThePages(WindowPreferences window, Preferences preferences)
    {
        var texts = new Dictionary<PreferencesPage, List<string>>();
        foreach (var page in Enum.GetValues<PreferencesPage>())
        {
            preferences.Page = page;
            window.Settle();
            var keys = KeysOn(window);
            texts[page] = VisibleTexts.Of(window).Where(text => !keys.Contains(text)).ToList();
        }

        preferences.Page = PreferencesPage.Interface;
        window.Settle();
        return texts;
    }

    // A Chinese text can hold an English word, as IP.
    private static bool IsEnglish(string text) =>
        text.Any(char.IsAsciiLetter) && !text.Any(letter => char.GetUnicodeCategory(letter) == System.Globalization.UnicodeCategory.OtherLetter);

    [AvaloniaFact]
    public void Pick_ChineseThenEnglish_TranslatesTheFourPagesAtOnce()
    {
        var provider = TestServiceProviderFactory.Create();
        provider.GetRequiredService<LanguageWatcher>().Attach();
        var preferences = provider.GetRequiredService<Preferences>();
        var (window, dialog) = ShowInWindow(provider);
        var english = TextsOfThePages(window, preferences);

        try
        {
            PickLanguage(dialog, "简体中文");
            Assert.Same(LanguageChoice.Chinese, preferences.Interface.Language);
            Assert.Equal("偏好设置", window.Title);
            Assert.Equal(["界面", "保存与加载", "键位映射", "同步"], Tabs(dialog).Select(tab => tab.Header as string));
            var chinese = TextsOfThePages(window, preferences);

            Assert.Superset(new HashSet<string> { "语言 (Language)", "简体中文", "页脚", "日志" }, chinese[PreferencesPage.Interface].ToHashSet());
            Assert.Superset(new HashSet<string> { "全部重置", "编辑", "项目树", "撤销", "检查" }, chinese[PreferencesPage.Keymap].ToHashSet());
            Assert.Superset(new HashSet<string> { "状态", "未启动", "连接", "还原" }, chinese[PreferencesPage.Sync].ToHashSet());
            Assert.Contains("Windows 临时文件夹", chinese[PreferencesPage.SaveLoad]);
            Assert.Empty(chinese.Values.SelectMany(texts => texts).Where(IsEnglish));

            PickLanguage(dialog, "English");
            Assert.Equal(english, TextsOfThePages(window, preferences));
            Assert.Equal("Preferences", window.Title);
        }
        finally
        {
            UiText.SetTable(Application.Current!, TextTable.English);
        }
    }

    [AvaloniaFact]
    public void Words_OfTheStatusTheScopesAndTheCommands_AreInTheChineseFile()
    {
        var table = LanguageChoice.Chinese.Table();
        var shortcuts = TestServiceProviderFactory.Create().GetRequiredService<ShortcutTable>();
        var texts = Enum.GetValues<SyncPhase>().Select(SyncPhaseText.Of)
            .Concat(shortcuts.Scopes.Select(scope => scope.Heading))
            .Concat(shortcuts.Scopes.SelectMany(scope => scope.Entries).Select(entry => entry.Label))
            .Concat(["Connect", "Connecting..."])
            .ToList();

        Assert.Empty(texts.Where(text => table.Of(text) == text));
    }
}
