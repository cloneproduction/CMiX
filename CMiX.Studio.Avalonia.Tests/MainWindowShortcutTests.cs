using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Areas;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests
{
    // The keys of the main window: undo, redo, the panels and the maximize of an area. The gestures come from the shortcut map.
    public class MainWindowShortcutTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        [AvaloniaFact]
        public void Press_CtrlZThenCtrlShiftZ_UndoesAndRedoesTheStep()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            var items = viewModel.Project.CompositionManager.ManagerData.Items;
            viewModel.Project.CompositionManager.AddItem(typeof(Composition));
            TestServiceProviderFactory.Pump();
            window.Focus();
            Assert.Single(items);

            window.Press(PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Empty(items);

            window.Press(PhysicalKey.Z, RawInputModifiers.Control | RawInputModifiers.Shift);
            Assert.Single(items);
        }

        [AvaloniaFact]
        public void KeyBindings_OfTheWindow_FollowTheMap()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            var undo = window.KeyBindings.Single(binding => Equals(binding.Gesture, new KeyGesture(Key.Z, KeyModifiers.Control)));
            var gesture = new KeyGesture(Key.U, KeyModifiers.Control | KeyModifiers.Alt);

            viewModel.Shortcuts.Set("Edit.Undo", gesture);
            TestServiceProviderFactory.Pump();

            Assert.Equal(gesture, undo.Gesture);
        }

        [AvaloniaFact]
        public void KeyBindings_OfTheWindow_HoldTheUndoAndRedoCommands()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();

            KeyBinding For(string name) => window.KeyBindings.Single(binding => Equals(binding.Gesture, viewModel.Shortcuts[name]));

            Assert.Same(viewModel.UndoCommand, For("Edit.Undo").Command);
            Assert.Same(viewModel.RedoCommand, For("Edit.Redo").Command);
            Assert.Same(viewModel.RedoCommand, For("Edit.RedoAlt").Command);
        }

        [AvaloniaFact]
        public void KeyBindings_OfTheWindow_HoldThePanelCommands()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            var panelFocus = window.PanelFocus!;

            KeyBinding For(string name) => window.KeyBindings.Single(binding => Equals(binding.Gesture, viewModel.Shortcuts[name]));

            Assert.Same(panelFocus.NextPanelCommand, For("Window.NextPanel").Command);
            Assert.Same(panelFocus.PreviousPanelCommand, For("Window.PreviousPanel").Command);
            Assert.Same(panelFocus.FocusPanel1Command, For("Window.FocusPanel1").Command);
            Assert.Same(panelFocus.FocusPanel2Command, For("Window.FocusPanel2").Command);
            Assert.Same(panelFocus.FocusPanel3Command, For("Window.FocusPanel3").Command);
            Assert.Same(panelFocus.FocusPanel4Command, For("Window.FocusPanel4").Command);

            // Tree.Focus has no default gesture. Its binding takes the gesture that the user sets.
            var gesture = new KeyGesture(Key.T, KeyModifiers.Control);
            viewModel.Shortcuts.Set("Tree.Focus", gesture);
            TestServiceProviderFactory.Pump();
            Assert.Same(panelFocus.FocusTreeCommand, For("Tree.Focus").Command);
        }

        [AvaloniaFact]
        public void KeyBindings_OfTheWindow_HoldTheMaximizeOfTheAreasOnCtrlSpace()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            var areas = window.FindControl<PanelAreas>("panelAreas")!;

            var maximize = window.KeyBindings.Single(binding => Equals(binding.Gesture, viewModel.Shortcuts["Window.MaximizeArea"]));

            Assert.Equal(new KeyGesture(Key.Space, KeyModifiers.Control), viewModel.Shortcuts["Window.MaximizeArea"]);
            Assert.Same(areas.ToggleMaximizeCommand, maximize.Command);
        }

        // The pointer is over the PanelSide of the right area.
        private (MainWindow Window, PanelAreas Areas, AreaLeaf Right) ShowPointerOverTheRightArea()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            var areas = window.FindControl<PanelAreas>("panelAreas")!;
            var right = viewModel.Areas.Leaves()[(int)PanelSidePosition.Right];
            var panel = TestServiceProviderFactory.PanelSideAt(window, PanelSidePosition.Right);
            window.MouseMove(panel.TranslatePoint(new Point(panel.Bounds.Width / 2, panel.Bounds.Height / 2), window)!.Value);
            TestServiceProviderFactory.Pump();
            return (window, areas, right);
        }

        [AvaloniaFact]
        public void Press_CtrlSpaceTwiceOverAnArea_MaximizesTheAreaThenRestoresTheTree()
        {
            var (window, areas, right) = ShowPointerOverTheRightArea();
            window.Focus();

            window.Press(PhysicalKey.Space, RawInputModifiers.Control);
            Assert.Same(right, areas.Tree!.Maximized);
            Assert.True(areas.HostOf(right)!.IsVisible);
            Assert.False(areas.HostOf(areas.Tree!.Leaves()[0])!.IsVisible);

            window.Press(PhysicalKey.Space, RawInputModifiers.Control);
            Assert.Null(areas.Tree!.Maximized);
            Assert.True(areas.HostOf(areas.Tree!.Leaves()[0])!.IsVisible);
        }

        [AvaloniaFact]
        public void Press_CtrlSpaceInATextBox_MaximizesTheAreaUnderThePointer()
        {
            var (window, areas, right) = ShowPointerOverTheRightArea();
            var box = window.GetVisualDescendants().OfType<TextBoxSearchTree>().First().GetVisualDescendants().OfType<TextBox>().First();
            Assert.True(box.Focus());
            TestServiceProviderFactory.Pump();

            window.Press(PhysicalKey.Space, RawInputModifiers.Control);

            Assert.Same(right, areas.Tree!.Maximized);
        }

        [AvaloniaFact]
        public void KeyBindings_OfTheWindow_HoldTheOpenCommandOfTheMenuOnCtrlO()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            TestServiceProviderFactory.Pump();

            var open = window.KeyBindings.Single(binding => Equals(binding.Gesture, viewModel.Shortcuts["File.Open"]));
            var row = window.GetVisualDescendants().OfType<Menu>().First().Items.OfType<MenuItem>().First()
                .Items.OfType<MenuItem>().Single(item => Equals(item.Header, "Open"));

            Assert.Equal(new KeyGesture(Key.O, KeyModifiers.Control), viewModel.Shortcuts["File.Open"]);
            Assert.Same(viewModel.ProjectFile.OpenProjectCommand, open.Command);
            Assert.Equal(new KeyGesture(Key.O, KeyModifiers.Control), row.InputGesture);
        }

        [AvaloniaFact]
        public void KeyBindings_OfTheWindow_HoldTheNewSaveAndSaveAsCommandsOfTheMenu()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            TestServiceProviderFactory.Pump();
            var rows = window.GetVisualDescendants().OfType<Menu>().First().Items.OfType<MenuItem>().First().Items.OfType<MenuItem>().ToList();

            KeyBinding For(string name) => window.KeyBindings.Single(binding => Equals(binding.Gesture, viewModel.Shortcuts[name]));
            MenuItem Row(string header) => rows.Single(item => Equals(item.Header, header));

            Assert.Equal(new KeyGesture(Key.N, KeyModifiers.Control), viewModel.Shortcuts["File.New"]);
            Assert.Equal(new KeyGesture(Key.S, KeyModifiers.Control), viewModel.Shortcuts["File.Save"]);
            Assert.Equal(new KeyGesture(Key.S, KeyModifiers.Control | KeyModifiers.Shift), viewModel.Shortcuts["File.SaveAs"]);
            Assert.Same(viewModel.ProjectFile.NewProjectCommand, For("File.New").Command);
            Assert.Same(viewModel.ProjectFile.SaveProjectCommand, For("File.Save").Command);
            Assert.Same(viewModel.ProjectFile.SaveAsProjectCommand, For("File.SaveAs").Command);
            Assert.Equal(viewModel.Shortcuts["File.New"], Row("New").InputGesture);
            Assert.Equal(viewModel.Shortcuts["File.Save"], Row("Save").InputGesture);
            Assert.Equal(viewModel.Shortcuts["File.SaveAs"], Row("Save As").InputGesture);
        }

        // Alt is a part of the tree keys. Alone, it must not give the keyboard to the main menu.
        [AvaloniaFact]
        public void Press_AltAlone_LeavesTheMainMenuAsItWas()
        {
            var (_, window, _) = windows.ShowMainWindow();
            TestServiceProviderFactory.Pump();
            window.Focus();
            var menu = window.GetVisualDescendants().OfType<Menu>().First();
            var file = menu.Items.OfType<MenuItem>().First();

            window.Press(PhysicalKey.AltLeft, RawInputModifiers.None);

            // Avalonia shows the access keys at the press of Alt, and opens the menu at its release when they show.
            Assert.False(window.GetValue(global::Avalonia.Controls.Primitives.AccessText.ShowAccessKeyProperty));
            Assert.False(file.IsSelected);
            Assert.False(file.IsSubMenuOpen);
            Assert.False(menu.IsKeyboardFocusWithin);
        }
    }
}
