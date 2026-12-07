using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Ellipse = Avalonia.Controls.Shapes.Ellipse;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Settings;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Panels;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests.Settings
{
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

        private (ShortcutMap Map, ShortcutTable Settings, SettingsShortcut View) Show()
        {
            var map = new ShortcutMap(temp.PathOf(ShortcutMap.FileName));
            var settings = new ShortcutTable(map);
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

            var headers = view.GetVisualDescendants().OfType<TextBlock>().Where(text => text.Name == "scopeHeader").Select(text => text.Text);

            Assert.Equal(new[] { "Edit", "File", "Window", "Tree", "List" }, headers);
        }

        [AvaloniaFact]
        public void Chord_PressedInABox_ChangesTheTreeBinding()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            viewModel.MainMenu.Preferences.OpenPageCommand.Execute(PreferencesPage.Keymap);
            TestServiceProviderFactory.Pump();
            var menu = window.GetVisualDescendants().OfType<Views.Menus.MenuMain>().Single();
            var flyout = (Flyout)FlyoutBase.GetAttachedFlyout(menu.FindControl<Border>("preferencesHost")!)!;
            Assert.True(flyout.IsOpen);
            var box = Box((Control)flyout.Content!, "List.Rename");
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

            Assert.Equal(new[] { "List.Rename", "List.Remove" }, marks.Select(mark => ((ShortcutEntry)mark.DataContext!).Name));
            var expected = ((ISolidColorBrush)Application.Current!.FindResource("WarningMutedBrush")!).Color;
            Assert.All(marks, mark => Assert.Equal(expected, ((ISolidColorBrush)mark.Fill!).Color));
            Assert.Contains("Remove", ToolTip.GetTip(Box(view, "List.Rename").GetVisualAncestors().OfType<CMiX.UI.Controls.Parts.ContentCaptioned>().First()) as string);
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

            var reset = box.ContextMenu!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "Reset"));

            Assert.Same(entry.ResetCommand, box.ResetCommand);
            Assert.Same(entry.ResetCommand, reset.Command);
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
}
