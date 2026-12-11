using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views.Areas;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Panels;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeTestScreen;

namespace CMiX.Studio.Avalonia.Tests.Tree
{
    // The way out of the tree search. Text in the field means the filter is on, and the entries stay dimmed until the text is cleared.
    // Escape in the tree clears an active search: the focus and the cursor entry stay. Tree.ClearSearch (Alt+F) clears it from anywhere
    // and puts the focus on the cursor entry. While the filter is on and the focus is not in the field, the field has the accent border,
    // and with the focus in the tree the hint strip shows the keys of the filter.
    public class ProjectTreeSearchExitTests : IDisposable
    {
        private readonly TestWindows windows = new();
        private PanelProjectTree? view;

        // A grab that a test leaves running would take the input of the next tests, so it ends here.
        public void Dispose()
        {
            windows.Dispose();
            view?.Grab.Detach();
        }

        private sealed record Scene(MainWindow Window, Main ViewModel, PanelProjectTree View, TextBoxSearchTree Box)
        {
            public ProjectTree Tree => ViewModel.ProjectTree;
            public TreeNode LayerNode(int index) => Tree.CompositionNodes()[0].Children[0].Children[index];
            public TextBox Input => Box.Field.GetVisualDescendants().OfType<TextBox>().First();
            public IInputElement? Focused => Window.FocusManager!.GetFocusedElement();
        }

        // One composition with three layers. Every entry is open. The composition is selected.
        private Scene Show()
        {
            var main = TreeMainScreen.Show(windows);
            view = main.View;
            var box = main.Window.GetVisualDescendants().OfType<TextBoxSearchTree>().Single();
            var screen = new Scene(main.Window, main.ViewModel, main.View, box);
            screen.Tree.SelectedNode = main.CompositionNode;
            Settle(main.Window);
            return screen;
        }

        // Focuses the field and types the name of the second layer: one entry matches.
        private static TreeNode SearchOneLayer(Scene screen)
        {
            var layer = screen.LayerNode(1);
            screen.Box.Field.FocusInput();
            Settle(screen.Window);
            screen.Box.Field.Text = layer.Header;
            Settle(screen.Window);
            Assert.Equal(new[] { layer }, screen.Tree.SearchMatches);
            Assert.True(screen.Tree.IsSearchActive);
            return layer;
        }

        // The search is off: no text, no match entry, no dimmed entry and no dimmed cover.
        private static void AssertNoSearch(Scene screen)
        {
            Assert.Equal(string.Empty, screen.Tree.SearchText);
            Assert.False(screen.Tree.IsSearchActive);
            foreach (var node in All(screen.Tree.Roots))
                Assert.False(node.IsSearchMatch, $"{node.Header} is a match.");
            Assert.All(screen.View.Entries.RealizedEntries, entry => Assert.DoesNotContain(EntryTree.DimmedClass, entry.Classes));
        }

        private static void AssertFocusOnCursorEntry(Scene screen)
        {
            Assert.NotNull(screen.Tree.CursorNode);
            Assert.Same(screen.View.Entries.EntryOf(screen.Tree.CursorNode!), screen.Focused);
        }

        private static Color BorderColorOf(Scene screen) =>
            ((ISolidColorBrush)screen.Input.GetVisualDescendants().OfType<Border>().First(border => border.Name == "border").BorderBrush!).Color;

        private static Color AccentColor => ((ISolidColorBrush)Application.Current!.FindResource("AccentBrush")!).Color;

        // ---------------------------------------------------------------- Escape in the tree

        [AvaloniaFact]
        public void Escape_InTreeAfterDownFromSearch_ClearsSearchAndDim()
        {
            var screen = Show();
            SearchOneLayer(screen);
            screen.Window.Press(PhysicalKey.ArrowDown);
            Assert.False(screen.Input.IsFocused);
            var cursor = screen.Tree.CursorNode;
            Assert.Contains(screen.Tree.Roots, root => !root.IsSearchMatch);

            screen.Window.Press(PhysicalKey.Escape);

            AssertNoSearch(screen);
            Assert.Same(cursor, screen.Tree.CursorNode);
            AssertFocusOnCursorEntry(screen);
        }

        // The cursor entry is under a closed entry: the end of the search opens its parents, so the focused entry stays in sight.
        [AvaloniaFact]
        public void Escape_InTreeAfterAClickOnAnEntry_ClearsSearchAndDimAndKeepsTheCursorEntryOpen()
        {
            var screen = Show();
            var layers = screen.LayerNode(0).Parent!;
            layers.IsExpanded = false;
            Settle(screen.Window);
            var layer = SearchOneLayer(screen);
            Assert.False(layers.IsExpanded);

            screen.Window.Click(screen.View.Entries.EntryOf(layer)!);
            Assert.Same(layer, screen.Tree.CursorNode);
            Assert.Equal(layer.Header, screen.Tree.SearchText);

            screen.Window.Press(PhysicalKey.Escape);

            AssertNoSearch(screen);
            Assert.True(layers.IsExpanded);
            Assert.Same(layer, screen.Tree.CursorNode);
            AssertFocusOnCursorEntry(screen);
        }

        [AvaloniaFact]
        public void Escape_InTreeWithNoSearch_ChangesNothing()
        {
            var screen = Show();
            var layer = screen.LayerNode(1);
            screen.Tree.CursorNode = layer;
            Settle(screen.Window);
            screen.View.Entries.EntryOf(layer)!.Focus(NavigationMethod.Tab);
            Settle(screen.Window);
            var expanded = All(screen.Tree.Roots).Select(node => node.IsExpanded).ToList();
            var selected = screen.Tree.SelectedNode;

            screen.Window.Press(PhysicalKey.Escape);

            Assert.Same(layer, screen.Tree.CursorNode);
            Assert.Same(selected, screen.Tree.SelectedNode);
            AssertFocusOnCursorEntry(screen);
            Assert.Equal(expanded, All(screen.Tree.Roots).Select(node => node.IsExpanded).ToList());
            Assert.Equal(string.Empty, screen.Tree.SearchText);
        }

        // ---------------------------------------------------------------- Tree.ClearSearch (Alt+F)

        [AvaloniaFact]
        public void AltF_InTheTextBoxSearchTree_ClearsSearchAndFocusesTheCursorEntry()
        {
            var screen = Show();
            SearchOneLayer(screen);
            Assert.True(screen.Input.IsFocused);

            screen.Window.Press(PhysicalKey.F, RawInputModifiers.Alt);

            AssertNoSearch(screen);
            Assert.False(screen.Input.IsFocused);
            AssertFocusOnCursorEntry(screen);
        }

        [AvaloniaFact]
        public void AltF_InAnotherPanel_ClearsSearchAndFocusesTheCursorEntry()
        {
            var screen = Show();
            SearchOneLayer(screen);
            var other = screen.Window.GetVisualDescendants().OfType<PanelSide>()
                .First(host => host.IsEffectivelyVisible && !host.GetVisualDescendants().OfType<PanelProjectTree>().Any());
            screen.Window.PanelFocus!.FocusPanel(other);
            Settle(screen.Window);
            Assert.True(other.IsKeyboardFocusWithin);

            screen.Window.Press(PhysicalKey.F, RawInputModifiers.Alt);

            AssertNoSearch(screen);
            Assert.True(screen.View.IsKeyboardFocusWithin);
            AssertFocusOnCursorEntry(screen);
        }

        [AvaloniaFact]
        public void AltF_DuringAGrab_DoesNothing()
        {
            var screen = Show();
            screen.Tree.CursorNode = screen.LayerNode(1);
            Settle(screen.Window);
            screen.View.Entries.EntryOf(screen.LayerNode(1))!.Focus(NavigationMethod.Tab);
            Settle(screen.Window);
            screen.Window.Press(PhysicalKey.G);
            Assert.True(screen.View.Grab.IsGrabbing);

            screen.Window.Press(PhysicalKey.F, RawInputModifiers.Alt);

            Assert.True(screen.View.Grab.IsGrabbing);
            Assert.False(screen.Tree.IsSearchActive);
        }

        [AvaloniaFact]
        public void ClearSearchCommand_WithNoSearch_CannotRun()
        {
            var screen = Show();

            Assert.False(screen.Tree.ClearSearchCommand.CanExecute(null));
            screen.Tree.SearchText = "   ";
            Assert.False(screen.Tree.ClearSearchCommand.CanExecute(null));
            screen.Tree.SearchText = "Layer";
            Assert.True(screen.Tree.ClearSearchCommand.CanExecute(null));
        }

        [AvaloniaFact]
        public void KeyBindings_OfTheWindow_HoldTheClearSearchCommandOnAltF()
        {
            var screen = Show();

            var binding = screen.Window.KeyBindings.Single(candidate => Equals(candidate.Gesture, screen.ViewModel.Shortcuts["Tree.ClearSearch"]));

            Assert.Same(screen.Tree.ClearSearchCommand, binding.Command);
            Assert.Equal(new KeyGesture(Key.F, KeyModifiers.Alt), screen.ViewModel.Shortcuts["Tree.ClearSearch"]);
        }

        // Alt+F is Tree.ClearSearch. An access key on F in the main menu (a header with "_F") would take Alt+F first and open the menu.
        [AvaloniaFact]
        public void Headers_OfTheMainMenu_HaveNoAccessKeyOnF()
        {
            var screen = Show();
            var menu = screen.Window.GetVisualDescendants().OfType<Menu>().First();

            static IEnumerable<MenuItem> ItemsOf(ItemsControl control) =>
                control.Items.OfType<MenuItem>().SelectMany(item => new[] { item }.Concat(ItemsOf(item)));

            var headers = ItemsOf(menu).Select(item => item.Header).OfType<string>().ToList();
            Assert.NotEmpty(headers);
            Assert.DoesNotContain(headers, header => header.Contains("_F", StringComparison.OrdinalIgnoreCase));
        }

        // ---------------------------------------------------------------- the look of the filter

        [AvaloniaFact]
        public void Down_FromTheSearchWithAText_GivesTheFieldNoAccentBorder()
        {
            var screen = Show();
            SearchOneLayer(screen);

            screen.Window.Press(PhysicalKey.ArrowDown);

            Assert.False(screen.Box.Field.IsKeyboardFocusWithin);
            Assert.NotEqual(AccentColor, BorderColorOf(screen));
        }

        [AvaloniaFact]
        public void Focus_TheTreeWithAnEmptyField_GivesTheFieldNoAccentBorder()
        {
            var screen = Show();
            screen.Box.Field.FocusInput();
            Settle(screen.Window);

            screen.Window.Press(PhysicalKey.ArrowDown);

            Assert.True(screen.View.IsKeyboardFocusWithin);
            Assert.NotEqual(AccentColor, BorderColorOf(screen));
        }

        [AvaloniaFact]
        public void Down_FromTheSearchWithAText_ShowsTheFilterHintsThenTheIdleHintsAfterEscape()
        {
            var screen = Show();
            SearchOneLayer(screen);
            Assert.Equal(TreeHintMode.Search, screen.View.HintMode);

            screen.Window.Press(PhysicalKey.ArrowDown);

            Assert.Equal(TreeHintMode.Filter, screen.View.HintMode);
            var hints = screen.View.HintStrip.Hints!;
            Assert.Equal(new[] { "clear search", "edit search" }, hints.Take(2).Select(hint => hint.Words));
            Assert.Equal(TreeKeyHints.Escape, hints[0].Keys.Single());
            Assert.Equal("Ctrl+F", hints[1].Keys.Single());

            screen.Window.Press(PhysicalKey.Escape);

            Assert.Equal(TreeHintMode.Idle, screen.View.HintMode);
            Assert.Equal("move", screen.View.HintStrip.Hints![0].Words);
        }
    }
}
