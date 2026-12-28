using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Shell.Settings;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;
using Ellipse = Avalonia.Controls.Shapes.Ellipse;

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
        var settings = new ShortcutTable(map, watcher);
        var view = new SettingsShortcut { DataContext = settings };
        windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
        Dispatcher.UIThread.RunJobs();
        return (map, settings, view);
    }

    private static TextBoxKeyGesture Box(Control view, string name) =>
        view.GetVisualDescendants().OfType<TextBoxKeyGesture>().Single(box => box.DataContext is ShortcutEntry entry && entry.Name == name);

    [AvaloniaFact]
    public void Show_TheView_ShowsOneTextBoxKeyGesturePerEntry()
    {
        var (map, _, view) = Show();

        var boxes = view.GetVisualDescendants().OfType<TextBoxKeyGesture>().ToList();

        Assert.Equal(map.Names, boxes.Select(box => ((ShortcutEntry)box.DataContext!).Name));
        Assert.Equal(map["List.Rename"], Box(view, "List.Rename").Gesture);
    }

    [AvaloniaFact]
    public void Show_TheView_ShowsTheListGroupAfterTheTreeGroup()
    {
        var (_, _, view) = Show();

        var headers = view.GetVisualDescendants().OfType<ExpanderIndented>().Select(scope => scope.Header as string);

        Assert.Equal(["Edit", "File", "Window", "Tree", "List", "Curve"], headers);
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
        var rename = window.KeyBindings.Single(binding => ReferenceEquals(binding.Command, viewModel.ProjectTree.RenameSelectedByKeyCommand));
        Assert.Equal(gesture, rename.Gesture);
    }

    [AvaloniaFact]
    public void Show_AConflictEntry_ShowsTheMark()
    {
        var (map, _, view) = Show();
        map.Set("List.Rename", new KeyGesture(Key.Delete));
        Dispatcher.UIThread.RunJobs();

        var marks = view.GetVisualDescendants().OfType<Ellipse>().Where(e => e.Name == "conflictMark" && e.IsVisible).ToList();

        Assert.Equal(["List.Rename", "List.Remove"], marks.Select(mark => ((ShortcutEntry)mark.DataContext!).Name));
        var expected = ((ISolidColorBrush)Application.Current!.FindResource("WarningMutedBrush")!).Color;
        Assert.All(marks, mark => Assert.Equal(expected, ((ISolidColorBrush)mark.Fill!).Color));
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
}
