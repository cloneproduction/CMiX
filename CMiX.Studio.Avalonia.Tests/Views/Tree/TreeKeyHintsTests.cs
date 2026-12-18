using System.IO;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.KeyHints;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree
{
    // The key hints of the tree view: the keys of the mode of the tree (idle, search, filter, grab), with the gestures of the shortcut map.
    // The footer of the main window shows them (MainWindowFooterTests).
    public class TreeKeyHintsTests : IDisposable
    {
        private sealed record Shown(Window Window, TextBoxSearchTree Box, PanelProjectTree View);

        private Window? window;
        private readonly TempFolder temp = TempFolder.PathOnly("interface");

        public void Dispose()
        {
            window?.Close();
            temp.Dispose();
        }

        // The search field over the tree, as in the bar of the panel. The width is the width of one side panel of the main window.
        private (Shown Shown, Scene Scene) Show()
        {
            var scene = CreateScene([3]);
            var (shown, box) = TreeTestScreen.ShowWithSearch(scene.Tree, PanelWidth, 500);
            window = shown.Window;
            return (new Shown(shown.Window, box, shown.View), scene);
        }

        // About one half of the main window (908 wide, two side panels).
        private const double PanelWidth = 440;

        private static void Pump(Shown screen)
        {
            Dispatcher.UIThread.RunJobs();
            TreeTestScreen.Settle(screen.Window);
        }

        private static IReadOnlyList<KeyHint> Hints(Shown screen) => KeyHintSource.GetHints(screen.View)!;

        private static string[] Words(Shown screen) => Hints(screen).Select(hint => hint.Words).ToArray();

        private static string[] Keys(Shown screen) => Hints(screen).SelectMany(hint => hint.Keys).ToArray();

        private static void FocusEntry(Shown screen, CMiX.Studio.Avalonia.Tree.Nodes.TreeNode node)
        {
            Assert.True(screen.View.Entries.EntryOf(node)!.Focus(NavigationMethod.Tab));
            Pump(screen);
        }

        [AvaloniaFact]
        public void Show_TheTree_GivesTheIdleHintsToTheView()
        {
            var (screen, _) = Show();

            Assert.Equal(TreeHintMode.Idle, screen.View.HintMode);
            Assert.Equal(new[] { "move", "select", "open", "menu", "add", "inspect", "undo" }, Words(screen));
            Assert.Equal(new[] { TreeKeyHints.Arrows, TreeKeyHints.Enter, "E", "W", "Shift+A", "Space", "Ctrl+Z" }, Keys(screen));
        }

        [AvaloniaFact]
        public void Show_TheTree_ShowsNoStripInTheView()
        {
            var (screen, _) = Show();

            Assert.Empty(screen.View.GetVisualDescendants().OfType<KeyHintStrip>());

            // The entries reach the bottom of the view.
            var entriesArea = screen.View.Scroller;
            Assert.Equal(screen.View.Bounds.Height, entriesArea.TranslatePoint(new Point(0, entriesArea.Bounds.Height), screen.View)!.Value.Y, 0.5);
        }

        [AvaloniaFact]
        public void FocusSearch_TheFieldHasTheFocus_ShowsTheSearchHintsThenTheIdleHintsAgain()
        {
            var (screen, scene) = Show();

            screen.Box.Field.FocusInput();
            Pump(screen);

            Assert.Equal(TreeHintMode.Search, screen.View.HintMode);
            Assert.Equal(new[] { "next", "previous", "to tree", "clear" }, Words(screen));
            Assert.Equal(new[] { TreeKeyHints.Enter, TreeKeyHints.ShiftEnter, TreeKeyHints.Down, TreeKeyHints.Escape }, Keys(screen));

            FocusEntry(screen, scene.NodeA);

            Assert.Equal(TreeHintMode.Idle, screen.View.HintMode);
            Assert.Equal("move", Words(screen)[0]);
        }

        [AvaloniaFact]
        public void OpenMenu_TheMenuOfAnEntry_ShowsNoHintsThenTheIdleHintsAgain()
        {
            var (screen, scene) = Show();
            scene.Tree.SelectedNode = scene.NodeA;
            Pump(screen);
            FocusEntry(screen, scene.NodeA);
            PointAt(screen, scene.NodeA);

            scene.Tree.OpenMenuAtTargetCommand.Execute(null);
            Pump(screen);

            var menu = screen.View.Menu!;
            Assert.True(menu.IsOpen);
            Assert.Null(KeyHintPointer.GetContent(screen.Window));

            menu.Close();
            Pump(screen);

            Assert.Equal(TreeHintMode.Idle, screen.View.HintMode);
            Assert.Equal(new[] { "move", "select", "open", "menu", "add", "inspect", "undo" }, Words(screen));
            Assert.Same(Hints(screen), KeyHintPointer.GetContent(screen.Window)?.Hints);
        }

        // The headless platform does not give the moves near a popup to the window, so the test points at the entry.
        private static void PointAt(Shown screen, CMiX.Studio.Avalonia.Tree.Nodes.TreeNode node)
        {
            KeyHintPointer.Of(screen.Window)!.Point(screen.View.Entries.EntryOf(node));
            Pump(screen);
            Assert.Same(Hints(screen), KeyHintPointer.GetContent(screen.Window)?.Hints);
        }

        [AvaloniaFact]
        public void Rename_AnEntry_ShowsTheConfirmAndCancelHints()
        {
            var (screen, scene) = Show();
            scene.Tree.SelectedNode = scene.NodeA;
            Pump(screen);
            FocusEntry(screen, scene.NodeA);

            screen.Window.Press(PhysicalKey.F2);
            Pump(screen);
            screen.Window.MouseMove(screen.Box.TranslatePoint(new Point(screen.Box.Bounds.Width / 2, screen.Box.Bounds.Height / 2), screen.Window)!.Value);
            Dispatcher.UIThread.RunJobs();

            Assert.Same(TextBoxEditable.EditingHints, KeyHintPointer.GetContent(screen.Window)?.Hints);
        }

        [AvaloniaFact]
        public void OpenAddPanel_ByTheAddKey_ShowsNoHintsThenTheIdleHintsAgain()
        {
            var (screen, scene) = Show();
            FocusEntry(screen, scene.NodeA);
            PointAt(screen, scene.NodeA);

            scene.Tree.AddAtTargetCommand.Execute(null);
            Pump(screen);

            Assert.True(screen.View.MenuAddPanel.IsOpen);
            Assert.Null(KeyHintPointer.GetContent(screen.Window));

            screen.View.MenuAddPanel.Close();
            Pump(screen);

            Assert.Equal("move", Words(screen)[0]);
            Assert.Same(Hints(screen), KeyHintPointer.GetContent(screen.Window)?.Hints);
        }

        [AvaloniaFact]
        public void Set_ARemappedUndoAndNoMenuKey_ShowsTheNewUndoAndNoMenuHint()
        {
            var (screen, scene) = Show();

            scene.Tree.Shortcuts.Set("Edit.Undo", new KeyGesture(Key.U, KeyModifiers.Control));
            scene.Tree.Shortcuts.Set("Tree.Menu", null);
            Pump(screen);

            Assert.Equal(new[] { "move", "select", "open", "add", "inspect", "undo" }, Words(screen));
            Assert.Equal("Ctrl+U", Hints(screen).Single(hint => hint.Words == "undo").Keys.Single());
        }

        [Fact]
        public void ShowKeyHints_Changed_IsSavedAndKeepsTheRedisSettings()
        {
            var file = new StudioSettingsFile(temp.PathOf(StudioSettings.FileName));
            file.Save(new StudioSettings { Redis = new RedisSettings { Ip = "10.0.0.2", Port = 6390 } });
            var options = new InterfaceState(file);
            options.Load();
            Assert.True(options.ShowKeyHints);

            options.ShowKeyHints = false;
            file.SaveCurrent();

            var saved = file.Load();
            Assert.False(saved.Interface.ShowKeyHints);
            Assert.Equal("10.0.0.2", saved.Redis.Ip);
            Assert.Equal(6390, saved.Redis.Port);
            var loaded = new InterfaceState(file);
            loaded.Load();
            Assert.False(loaded.ShowKeyHints);
        }

        [Fact]
        public void Load_AFileWithNoInterface_ShowsTheKeyHints()
        {
            var path = temp.File(StudioSettings.FileName, JsonSerializer.Serialize(new { Redis = new { Ip = "127.0.0.1" } }));

            var options = new InterfaceState(new StudioSettingsFile(path));
            options.Load();

            Assert.True(options.ShowKeyHints);
        }
    }
}
