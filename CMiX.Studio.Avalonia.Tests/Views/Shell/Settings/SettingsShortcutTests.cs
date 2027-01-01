using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Shell.Settings;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using CMiX.UI.Themes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Settings;

// The Shortcuts view of the Keymap page of Preferences.
public class SettingsShortcutTests : IDisposable
{
    private readonly TempFolder temp = TempFolder.PathOnly("shortcuts");

    private readonly TestWindows windows = new();

    public void Dispose()
    {
        windows.Dispose();
        temp.Dispose();
    }

    private (ShortcutMap Map, ShortcutTable Settings, SettingsShortcut View) Show() => ShowFile(ShortcutMap.FileName, new InterfaceState());

    private (ShortcutMap Map, ShortcutTable Settings, SettingsShortcut View) ShowFile(string fileName, InterfaceState state)
    {
        var map = new ShortcutMap(temp.PathOf(fileName));
        var watcher = LanguageScope.WatcherOf(state);
        watcher.Attach();
        var settings = new ShortcutTable(map, watcher, new FakeKeyboardLanguage());
        var view = new SettingsShortcut { DataContext = settings };
        windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
        Dispatcher.UIThread.RunJobs();
        return (map, settings, view);
    }

    private static TextBoxKeyGesture Box(Control view, string name) =>
        view.GetVisualDescendants().OfType<TextBoxKeyGesture>().Single(box => box.DataContext is ShortcutEntry entry && entry.Name == name);

    [AvaloniaFact]
    public void Show_AllPlacesTogether_ShowEachEntry()
    {
        var (map, settings, view) = Show();
        var names = new HashSet<string>();

        foreach (var place in settings.Keyboard.Places)
        {
            settings.Keyboard.Place = place;
            Dispatcher.UIThread.RunJobs();
            names.UnionWith(view.GetVisualDescendants().OfType<TextBoxKeyGesture>().Select(box => ((ShortcutEntry)box.DataContext!).Name));
        }

        Assert.Equal(map.Names.Order(), names.Order());
    }

    [AvaloniaTheory]
    [InlineData("Project Tree", new[] { "Project Tree", "Tree", "Entries", "Global", "Edit", "File", "Window" })]
    [InlineData("Preview", new[] { "Preview", "Preview", "Global", "Edit", "File", "Window" })]
    [InlineData("Curve Editor", new[] { "Curve Editor", "Curve", "Global", "Edit", "File", "Window" })]
    public void Pick_APlace_ShowsItsScopesAndTheGlobalScopes(string name, string[] cards)
    {
        var (map, settings, view) = Show();
        var places = view.FindControl<ComboBox>("placeComboBox")!;

        places.SelectedItem = settings.Keyboard.Places.Single(place => place.Name == name);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(name, settings.Keyboard.Place.Name);
        Assert.Equal(cards, view.GetVisualDescendants().OfType<ExpanderIndented>().Select(card => card.Header as string));
        Assert.Contains(name, VisibleTexts.Of(places));
        Assert.Equal(map["Edit.Undo"], Box(view, "Edit.Undo").Gesture);
    }

    [AvaloniaFact]
    public void Chord_PressedInABox_ChangesTheTreeBinding()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.MainMenu.Preferences.OpenPageCommand.Execute(PreferencesPage.Keymap);
        TestServiceProviderFactory.Pump();
        var preferences = TestWindows.PreferencesOf(window);
        Assert.NotNull(preferences);
        var box = Box(preferences, "List.Rename");
        box.Focus();
        TestServiceProviderFactory.Pump();
        Assert.True(box.IsFocused);

        TopLevel.GetTopLevel(box)!.KeyPress(Key.R, RawInputModifiers.Control | RawInputModifiers.Shift, PhysicalKey.None, null);
        TestServiceProviderFactory.Pump();

        var gesture = new KeyGesture(Key.R, KeyModifiers.Control | KeyModifiers.Shift);
        Assert.Equal(gesture, viewModel.Shortcuts["List.Rename"]);
        // The key of the rename is a binding of the main window (see TreeKeysTests).
        var rename = window.KeyBindings.Single(binding => ReferenceEquals(binding.Command, viewModel.ProjectTree.ItemCommands.RenameSelectedByKeyCommand));
        Assert.Equal(gesture, rename.Gesture);
    }

    [AvaloniaFact]
    public void Show_AConflictEntry_ShowsTheMark()
    {
        var (map, _, view) = Show();
        map.Set("List.Rename", new KeyGesture(Key.Delete));
        Dispatcher.UIThread.RunJobs();

        var marks = view.GetVisualDescendants().OfType<TextBlock>().Where(text => text.DataContext is ShortcutEntry && text.Text == "!" && text.IsVisible).ToList();

        Assert.Equal(["List.Rename", "List.Remove"], marks.Select(mark => ((ShortcutEntry)mark.DataContext!).Name));
        var expected = ((ISolidColorBrush)Application.Current!.FindResource("StatusDangerBrush")!).Color;
        Assert.All(marks, mark => Assert.Equal(expected, ((ISolidColorBrush)mark.Foreground!).Color));
        Assert.Contains("Remove", ToolTip.GetTip(Box(view, "List.Rename").GetVisualAncestors().OfType<CMiX.UI.Controls.Parts.ContentCaptioned>().First()) as string);
    }

    [AvaloniaFact]
    public void Language_ChangedTwoTimes_TranslatesTheTooltipOfAConflict()
    {
        var state = new InterfaceState();
        var (map, _, view) = ShowFile(ShortcutMap.FileName, state);
        map.Set("List.Rename", new KeyGesture(Key.Delete));
        var row = Box(view, "List.Rename").GetVisualAncestors().OfType<CMiX.UI.Controls.Parts.ContentCaptioned>().First();

        LanguageScope.ChangeTwoTimes(state,
            () => Assert.Equal("Delete 也是\"移除\"的快捷键。", ToolTip.GetTip(row)),
            () => Assert.Equal("Delete is also the gesture of Remove.", ToolTip.GetTip(row)));
    }

    // The message keeps its language until the next save.
    [AvaloniaFact]
    public void SaveError_LanguageChangedTwoTimes_HasTheLanguageOfItsSave()
    {
        var state = new InterfaceState();
        var (_, settings, view) = ShowFile("bad\0name.json", state);
        var error = view.FindControl<TextBlock>("saveErrorText")!;

        void Save()
        {
            settings.ResetAllCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();
        }

        LanguageScope.ChangeTwoTimes(state,
            () =>
            {
                Save();
                Assert.StartsWith("快捷键未保存：", error.Text);
            },
            () =>
            {
                Assert.StartsWith("快捷键未保存：", error.Text);
                Save();
                Assert.StartsWith("The shortcuts are not saved: ", error.Text);
            });
    }

    [AvaloniaFact]
    public void Show_TheResetAllButton_HoldsTheResetAllCommand()
    {
        var (_, settings, view) = Show();

        var button = view.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "resetAllButton");

        Assert.Same(settings.ResetAllCommand, button.Command);
    }

    [AvaloniaFact]
    public void ResetMenu_OfABox_HoldsTheResetCommand()
    {
        var (_, _, view) = Show();
        var box = Box(view, "Tree.Open");
        var entry = (ShortcutEntry)box.DataContext!;

        var menu = ContextMenuRequest.Open(box)!;

        Assert.Same(entry.ResetCommand, box.ResetCommand);
        Assert.Single(menu.Items.OfType<MenuItem>(), item => Equals(item.Header, "Reset"));
    }

    [AvaloniaFact]
    public void SaveError_AfterAFailedSave_ShowsTheTextInTheDangerColor()
    {
        var (_, settings, view) = Show();
        var text = view.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "saveErrorText");
        Assert.False(text.IsVisible);
        // A file in the place of the folder makes each save fail.
        File.WriteAllText(temp.Path, string.Empty);

        Box(view, "Tree.Open").Gesture = new KeyGesture(Key.O);
        Dispatcher.UIThread.RunJobs();

        Assert.NotNull(settings.SaveError);
        Assert.True(text.IsVisible);
        Assert.Equal(settings.SaveError, text.Text);
        Assert.Equal(((ISolidColorBrush)Application.Current!.FindResource("StatusDangerBrush")!).Color, ((ISolidColorBrush)text.Foreground!).Color);
    }

    // The Keymap page in the Preferences window, with the main window that owns it.
    private (Main Main, WindowPreferences Window, SettingsShortcut View, ShortcutKeyboard Keyboard) ShowInPreferences() =>
        ShowInPreferences(new FakeKeyboardLanguage());

    private (Main Main, WindowPreferences Window, SettingsShortcut View, ShortcutKeyboard Keyboard) ShowInPreferences(FakeKeyboardLanguage language)
    {
        var (_, window, viewModel) = windows.ShowMainWindow(services => services.AddSingleton<IKeyboardLanguage>(language));
        viewModel.MainMenu.Preferences.OpenPageCommand.Execute(PreferencesPage.Keymap);
        TestServiceProviderFactory.Pump();
        LoseFocus(window);
        var preferences = TestWindows.PreferencesOf(window)!;
        var view = preferences.GetVisualDescendants().OfType<SettingsShortcut>().Single();
        return (viewModel, preferences, view, viewModel.MainMenu.Preferences.Shortcuts.Keyboard);
    }

    // Windows takes the focus from a window when another one opens. The headless platform does not.
    private static void LoseFocus(Window window)
    {
        ((Action)typeof(ITopLevelImpl).GetProperty("LostFocus")!.GetValue(window.PlatformImpl)!)();
        TestServiceProviderFactory.Pump();
    }

    private static void Press(Window window, Key key, RawInputModifiers modifiers)
    {
        window.KeyPress(key, modifiers, PhysicalKey.None, null);
        TestServiceProviderFactory.Pump();
    }

    private static void Release(Window window, Key key)
    {
        window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null);
        TestServiceProviderFactory.Pump();
    }

    private static string? LabelOf(ShortcutKeyboard keyboard, Key key) => keyboard.Keys.Single(candidate => candidate.Key.Key == key).Label;

    private static ScrollViewer ListsOf(SettingsShortcut view) => view.FindControl<ScrollViewer>("listScroller")!;

    private static ScrollViewer PageOf(SettingsShortcut view) => view.GetVisualAncestors().OfType<ScrollViewer>().First();

    private static bool Scrolls(ScrollViewer scroller) => scroller.Extent.Height > scroller.Viewport.Height + 0.5;

    [AvaloniaFact]
    public void KeyDown_Shift_ShowsTheShiftShortcutsWhileItIsHeld()
    {
        var (_, window, _, keyboard) = ShowInPreferences();
        Assert.Equal("Expand", LabelOf(keyboard, Key.E));

        Press(window, Key.LeftShift, RawInputModifiers.Shift);
        Assert.Equal("Expand Branch", LabelOf(keyboard, Key.E));

        Release(window, Key.LeftShift);
        Assert.Equal("Expand", LabelOf(keyboard, Key.E));
    }

    [AvaloniaFact]
    public void KeyDown_AKeyBelowTheView_ScrollsItsFirstLineIntoView()
    {
        var (_, window, view, _) = ShowInPreferences();
        window.Height = 480;
        TestServiceProviderFactory.Pump();
        var line = Box(view, "Tree.Grab");
        var scroller = ListsOf(view);
        bool IsInView() => line.TranslatePoint(new Point(0, line.Bounds.Height), scroller)!.Value.Y <= scroller.Bounds.Height + 0.5;
        Assert.False(IsInView());

        Press(window, Key.G, RawInputModifiers.None);

        Assert.True(IsInView());
    }

    [AvaloniaFact]
    public void Point_ALine_LightsItsKeyAndItsModifiers()
    {
        var (_, window, view, keyboard) = ShowInPreferences();
        var line = Box(view, "Tree.ExpandBranch");

        window.MouseMove(line.TranslatePoint(new Point(5, 5), window)!.Value);
        TestServiceProviderFactory.Pump();

        Assert.Equal("Tree.ExpandBranch", keyboard.PointedEntry?.Name);
        Assert.Equal("Expand Branch", LabelOf(keyboard, Key.E));
        Assert.True(keyboard.Keys.Single(key => key.Key.Key == Key.LeftShift).IsPressed);

        window.MouseMove(new Point(5, 5));
        TestServiceProviderFactory.Pump();

        Assert.Null(keyboard.PointedEntry);
        Assert.Equal("Expand", LabelOf(keyboard, Key.E));
    }

    [AvaloniaFact]
    public void Record_AShortcut_ChangesItsKeyAndPicksNone()
    {
        var (_, window, view, keyboard) = ShowInPreferences();
        Box(view, "List.Rename").Focus();
        TestServiceProviderFactory.Pump();

        Press(window, Key.J, RawInputModifiers.None);

        Assert.Null(keyboard.PressedKey);
        Assert.Equal("Rename", LabelOf(keyboard, Key.J));
    }

    [AvaloniaFact]
    public void KeyDown_UndoInPreferences_PicksTheKeyAndUndoesNothing()
    {
        var (main, window, _, keyboard) = ShowInPreferences();
        main.Project.CompositionManager.Edits.AddItem(typeof(CMiX.Core.Compositing.Composition));
        var items = main.Project.CompositionManager.ManagerData.Items.Count;

        Press(window, Key.Z, RawInputModifiers.Control);

        Assert.Equal(items, main.Project.CompositionManager.ManagerData.Items.Count);
        Assert.Equal(Key.Z, keyboard.PressedKey);
    }

    [AvaloniaFact]
    public void Close_ThePageTwoTimes_ClearsTheStateAndStopsTheKeys()
    {
        var (main, window, _, keyboard) = ShowInPreferences();

        for (var turn = 0; turn < 2; turn++)
        {
            main.MainMenu.Preferences.Page = PreferencesPage.Keymap;
            TestServiceProviderFactory.Pump();
            keyboard.ClickCommand.Execute(keyboard.Keys.Single(key => key.Key.Key == Key.LeftShift));
            Press(window, Key.E, RawInputModifiers.None);
            Assert.Equal(Key.E, keyboard.PressedKey);

            main.MainMenu.Preferences.Page = PreferencesPage.Interface;
            TestServiceProviderFactory.Pump();
            Assert.Equal(KeyModifiers.None, keyboard.LockedModifiers);
            Assert.Null(keyboard.PressedKey);

            Press(window, Key.LeftShift, RawInputModifiers.Shift);
            Press(window, Key.E, RawInputModifiers.Shift);
            Assert.Null(keyboard.PressedKey);
            Assert.Equal(KeyModifiers.None, keyboard.HeldModifiers);
            Release(window, Key.LeftShift);
        }
    }

    [AvaloniaFact]
    public void KeyDown_EThenItsReleaseTwoTimes_LightsItsLinesWhileItIsHeld()
    {
        var (_, window, view, _) = ShowInPreferences();
        List<Border> Lit() => view.GetVisualDescendants().OfType<Border>().Where(line => line.Classes.Contains("entry") && line.Classes.Contains("picked")).ToList();
        var expected = ((ISolidColorBrush)Application.Current!.FindResource("EntrySelectedBrush")!).Color;

        for (var turn = 0; turn < 2; turn++)
        {
            Press(window, Key.E, RawInputModifiers.None);
            Assert.Equal(["Tree.Expand", "Tree.CollapseOthers", "Tree.ExpandBranch", "Tree.CollapseAll"], Lit().Select(line => ((ShortcutEntry)line.DataContext!).Name));
            Assert.All(Lit(), line => Assert.Equal(expected, ((ISolidColorBrush)line.Background!).Color));

            Release(window, Key.E);
            Assert.Empty(Lit());
        }
    }

    // Only the lists scroll. In a low window the keyboard becomes smaller, so the lists keep their room.
    [AvaloniaFact]
    public void Resize_LowerAndHigherTwoTimes_KeepsRoomForTheLists()
    {
        var (_, window, view, _) = ShowInPreferences();
        var keyboard = view.GetVisualDescendants().OfType<PanelShortcutKeyboard>().Single();

        for (var turn = 0; turn < 2; turn++)
        {
            foreach (var height in new[] { 640, 300, 900 })
            {
                window.Height = height;
                TestServiceProviderFactory.Pump();

                Assert.False(Scrolls(PageOf(view)));
                Assert.Equal(PageOf(view).Viewport.Height, view.Bounds.Height, 0.5);
                Assert.True(keyboard.Bounds.Height > 0 && keyboard.Bounds.Height <= 0.6 * view.Bounds.Height);
                Assert.True(ListsOf(view).Bounds.Height >= 0.1 * view.Bounds.Height, $"The lists have {ListsOf(view).Bounds.Height} of {view.Bounds.Height} at {height}.");
            }
        }
    }

    [AvaloniaFact]
    public void Show_ThePageAtItsFirstSize_CutsNoTextOfTheBarAndNoKey()
    {
        var (_, _, view, _) = ShowInPreferences();

        var drawing = view.GetVisualDescendants().OfType<PanelKeyboardKeys>().Single();
        var width = new Rect(drawing.Bounds.Size).TransformToAABB(drawing.TransformToVisual(view)!.Value).Width;
        Assert.True(width >= drawing.Bounds.Width, $"The keyboard has {width} and it wants {drawing.Bounds.Width}.");
        var text = view.FindControl<TextBlock>("moreText")!;
        Assert.True(text.Bounds.Width >= text.TextLayout.WidthIncludingTrailingWhitespace - 0.5, "The text of the bar is cut.");
    }

    [AvaloniaFact]
    public void Show_TheLists_AreCardsOverTheFullWidth()
    {
        var (_, _, view, _) = ShowInPreferences();
        var scroller = ListsOf(view);
        var cards = view.GetVisualDescendants().OfType<ExpanderIndented>().Where(card => card.DataContext is ShortcutColumn).ToList();
        double LeftOf(Control control) => control.TranslatePoint(new Point(0, 0), scroller)!.Value.X;
        Color ColorOf(ExpanderIndented card) => ((ISolidColorBrush)card.Background!).Color;
        Color Token(string key) => ((ISolidColorBrush)Application.Current!.FindResource(key)!).Color;

        Assert.Equal(2, cards.Count);
        Assert.Equal(0, LeftOf(cards[0]), 0.5);
        Assert.Equal(cards[0].Bounds.Width, cards[1].Bounds.Width, 0.5);
        Assert.Equal(scroller.Viewport.Width, LeftOf(cards[1]) + cards[1].Bounds.Width, 0.5);
        Assert.All(cards, card => Assert.Equal(Token("SurfaceCardBrush"), ColorOf(card)));
        var groups = view.GetVisualDescendants().OfType<ExpanderIndented>().Where(card => card.DataContext is ShortcutScope).ToList();
        Assert.All(groups, group => Assert.Equal(Token("SurfaceRaisedBrush"), ColorOf(group)));
    }

    [AvaloniaFact]
    public void KeyDown_AKeyInAClosedCardTwoTimes_OpensItAndScrollsToTheLine()
    {
        var (_, window, view, keyboard) = ShowInPreferences();
        var scroller = ListsOf(view);
        var line = Box(view, "List.Remove");
        var column = keyboard.Place.Columns[0];

        for (var turn = 0; turn < 2; turn++)
        {
            column.IsExpanded = false;
            Settle();
            scroller.Offset = default;

            Press(window, Key.Delete, RawInputModifiers.None);
            Release(window, Key.Delete);
            Settle();

            Assert.True(line.IsEffectivelyVisible);
            var top = line.TranslatePoint(new Point(0, 0), scroller)!.Value.Y;
            Assert.InRange(top, 0, scroller.Bounds.Height - line.Bounds.Height + 0.5);
        }

        // The card opens on the clock, so a count of frames ends too early when a frame is fast.
        void Settle()
        {
            var time = Stopwatch.StartNew();
            while (time.Elapsed < 2 * ThemeMotion.Duration)
            {
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                TestServiceProviderFactory.Pump();
            }
        }
    }

    [AvaloniaFact]
    public void Click_AKeyBelowTheView_ScrollsItsLineIntoViewEachTime()
    {
        var (_, window, view, keyboard) = ShowInPreferences();
        var line = Box(view, "List.MoveDown");
        var scroller = ListsOf(view);
        bool IsInView() => line.TranslatePoint(new Point(0, line.Bounds.Height), scroller)!.Value.Y <= scroller.Bounds.Height + 0.5;
        var button = view.GetVisualDescendants().OfType<Button>().Single(key => key.DataContext is ShortcutKey { Key.Key: Key.Down });
        var center = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;

        for (var turn = 0; turn < 2; turn++)
        {
            scroller.Offset = default;
            TestServiceProviderFactory.Pump();
            Assert.False(IsInView());

            window.MouseMove(center);
            window.MouseDown(center, MouseButton.Left);
            window.MouseUp(center, MouseButton.Left);
            TestServiceProviderFactory.Pump();

            Assert.True(IsInView());
            Assert.Null(keyboard.PressedKey);
        }
    }

    // Windows sends no release of a key to a window that lost the focus.
    [AvaloniaFact]
    public void LostFocus_WhileAKeyIsHeldTwoTimes_PutsTheKeyOut()
    {
        var (_, window, _, keyboard) = ShowInPreferences();

        for (var turn = 0; turn < 2; turn++)
        {
            window.Activate();
            TestServiceProviderFactory.Pump();
            Press(window, Key.E, RawInputModifiers.None);
            Assert.Equal(Key.E, keyboard.PressedKey);

            ((Action)typeof(IWindowBaseImpl).GetProperty("Deactivated")!.GetValue(window.PlatformImpl)!)();
            TestServiceProviderFactory.Pump();
            Assert.Null(keyboard.PressedKey);
        }
    }

    [AvaloniaFact]
    public void KeyDown_AfterAnotherLanguageOfWindows_DrawsItsKeyboard()
    {
        var language = new FakeKeyboardLanguage();
        var (_, window, view, keyboard) = ShowInPreferences(language);
        int EnterRows() => keyboard.Keys.Single(key => key.Key.Key == Key.Enter).Key.Rows;
        Assert.Equal(1, EnterRows());

        language.PickFrench();
        Press(window, Key.A, RawInputModifiers.None);

        Assert.Equal(2, EnterRows());
        Assert.Equal(85, view.GetVisualDescendants().OfType<PanelShortcutKeyboard>().Single().GetVisualDescendants().OfType<Button>().Count());
    }
}
