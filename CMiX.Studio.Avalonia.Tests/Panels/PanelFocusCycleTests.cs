using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views.Areas;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Areas;
using CMiX.UI.Positioning;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeTestScreen;

namespace CMiX.Studio.Avalonia.Tests.Panels
{
    // Ctrl+Tab, Ctrl+Shift+Tab and Ctrl+1 to Ctrl+4 move the keyboard focus between the side panels. Each panel keeps its last
    // focused control. The white frame of the panel follows the focus. The panels are in the reading order of the area tree, and a
    // press in a panel gives it the focus.
    public class PanelFocusCycleTests : IDisposable
    {
        private sealed record Scene(Views.Windows.MainWindow Window, Main ViewModel, PanelSide Left, PanelSide Right)
        {
            public ProjectTree Tree => ViewModel.ProjectTree;
            public PanelProjectTree View => Left.GetVisualDescendants().OfType<PanelProjectTree>().Single();
            public TreeNode LayerNode => Tree.CompositionNodes()[0].Children[0].Children[0];
            public EntryTree LayerItem => View.Entries.EntryOf(LayerNode)!;
            public ComboBox RightPicker => Right.FindControl<ComboBox>("picker")!;
            public object? Focused => Window.FocusManager!.GetFocusedElement();
        }

        private Scene? screen;
        private readonly TestWindows windows = new();

        public void Dispose()
        {
            windows.Dispose();
            Dispatcher.UIThread.RunJobs();
        }

        // The tree on the left, the tabs on the right. One composition with one layer, and the layer is selected. With focusTree,
        // the focus is on the layer entry.
        private Scene Show(bool focusTree = true)
        {
            var (_, window, viewModel) = TreeMainScreen.Show(windows, layers: 1);

            var hosts = TestServiceProviderFactory.SidePanelsFromLeftToRight(window);
            screen = new Scene(window, viewModel, hosts[0], hosts[1]);
            screen.Tree.SelectedNode = screen.LayerNode;
            Settle(window);
            if (focusTree)
            {
                screen.LayerItem.Focus();
                Settle(window);
            }

            return screen;
        }

        private static bool IsIn(PanelSide panel, object? focused) =>
            focused is Visual visual && panel.IsVisualAncestorOf(visual);

        private static bool IsFrameOn(PanelSide panel) =>
            ReferenceEquals(panel.FindControl<BorderPositioned>("surface")!.BorderBrush, panel.FindResource("OutlinePanelActiveBrush"));

        [AvaloniaFact]
        public void Panels_OfTheMainWindow_AreTheTwoSidePanelsFromLeftToRight()
        {
            var screen = Show();

            Assert.Equal(new[] { screen.Left, screen.Right }, screen.Window.PanelFocus!.Panels());
        }

        [AvaloniaFact]
        public void Panels_AStackedSplit_AreInTheReadingOrderOfTheTree()
        {
            var screen = Show();
            screen.ViewModel.Areas.SplitArea(screen.ViewModel.Areas.Leaves()[1], SplitDirection.Vertical);
            Settle(screen.Window);
            var areas = screen.Window.GetVisualDescendants().OfType<PanelAreas>().Single();

            var expected = screen.ViewModel.Areas.Leaves()
                .Select(leaf => (PanelSide)areas.HostOf(leaf)!.Child!)
                .Where(panel => panel.Choice != PanelChoice.Tempo)
                .ToList();

            Assert.Equal(3, expected.Count);
            Assert.Equal(expected, screen.Window.PanelFocus!.Panels());
        }

        // A press on an empty place of the bar takes no focus of its own. The panel gets the focus, as in Cubase.
        [AvaloniaFact]
        public void Press_OnTheSurfaceOfAPanel_GivesThePanelTheFocus()
        {
            var screen = Show();
            var bar = screen.Right.FindControl<Border>("bar")!;
            var picker = screen.RightPicker;
            var empty = new Point((picker.Bounds.Right + bar.Bounds.Width) / 2, bar.Bounds.Height / 2);
            var point = bar.TranslatePoint(empty, screen.Window)!.Value;
            Assert.True(IsIn(screen.Left, screen.Focused));

            screen.Window.MouseDown(point, MouseButton.Left);
            screen.Window.MouseUp(point, MouseButton.Left);
            Settle(screen.Window);

            Assert.True(IsIn(screen.Right, screen.Focused), $"The focus is on {screen.Focused}.");
            Assert.True(IsFrameOn(screen.Right));
        }

        [AvaloniaFact]
        public void Press_CtrlTab_MovesTheFocusToTheNextPanelAndBack()
        {
            var screen = Show();

            screen.Window.Press(PhysicalKey.Tab, RawInputModifiers.Control);

            Assert.True(IsIn(screen.Right, screen.Focused));
            Assert.True(IsFrameOn(screen.Right));
            Assert.False(IsFrameOn(screen.Left));

            screen.Window.Press(PhysicalKey.Tab, RawInputModifiers.Control);

            Assert.Same(screen.LayerItem, screen.Focused);
            Assert.True(IsFrameOn(screen.Left));
            Assert.False(IsFrameOn(screen.Right));
        }

        [AvaloniaFact]
        public void Press_CtrlShiftTab_MovesTheFocusToThePreviousPanel()
        {
            var screen = Show();

            // The left panel is the first panel, so the previous panel is the last panel.
            screen.Window.Press(PhysicalKey.Tab, RawInputModifiers.Control | RawInputModifiers.Shift);
            Assert.True(IsIn(screen.Right, screen.Focused));

            screen.Window.Press(PhysicalKey.Tab, RawInputModifiers.Control | RawInputModifiers.Shift);
            Assert.Same(screen.LayerItem, screen.Focused);
        }

        [AvaloniaFact]
        public void Press_CtrlTabTwice_PutsTheFocusBackOnTheLastFocusedControl()
        {
            var screen = Show();
            screen.RightPicker.Focus();
            Settle(screen.Window);

            screen.Window.Press(PhysicalKey.Tab, RawInputModifiers.Control);
            Assert.Same(screen.LayerItem, screen.Focused);

            screen.Window.Press(PhysicalKey.Tab, RawInputModifiers.Control);
            Assert.Same(screen.RightPicker, screen.Focused);
        }

        [AvaloniaFact]
        public void Press_CtrlNumber_JumpsToThatPanel()
        {
            var screen = Show();

            screen.Window.Press(PhysicalKey.Digit2, RawInputModifiers.Control);
            Assert.True(IsIn(screen.Right, screen.Focused));
            Assert.True(IsFrameOn(screen.Right));

            screen.Window.Press(PhysicalKey.Digit1, RawInputModifiers.Control);
            Assert.Same(screen.LayerItem, screen.Focused);
            Assert.True(IsFrameOn(screen.Left));

            // There are two panels: Ctrl+3 and Ctrl+4 do nothing.
            screen.Window.Press(PhysicalKey.Digit3, RawInputModifiers.Control);
            Assert.Same(screen.LayerItem, screen.Focused);
            screen.Window.Press(PhysicalKey.Digit4, RawInputModifiers.Control);
            Assert.Same(screen.LayerItem, screen.Focused);
        }

        // With no last focused control, the focus goes to the cursor entry of the tree.
        [AvaloniaFact]
        public void Press_CtrlOneIntoATreePanelNeverFocused_FocusesTheCursorEntry()
        {
            var screen = Show(focusTree: false);
            screen.RightPicker.Focus();
            Settle(screen.Window);

            screen.Window.Press(PhysicalKey.Digit1, RawInputModifiers.Control);

            Assert.Same(screen.LayerItem, screen.Focused);
        }

        // Ctrl+Tab in a text box moves the focus to the next panel. It types nothing.
        [AvaloniaFact]
        public void Press_CtrlTabInATextBox_MovesTheFocusAndKeepsTheText()
        {
            var screen = Show();
            var box = screen.Left.GetVisualDescendants().OfType<TextBox>().First();
            box.Focus();
            Settle(screen.Window);
            var text = box.Text;

            screen.Window.Press(PhysicalKey.Tab, RawInputModifiers.Control);

            Assert.True(IsIn(screen.Right, screen.Focused));
            Assert.Equal(text, box.Text);

            // The text box is the last focused control of the left panel.
            screen.Window.Press(PhysicalKey.Tab, RawInputModifiers.Control);
            Assert.Same(box, screen.Focused);
        }

        [AvaloniaFact]
        public void FocusTreeCommand_FocusInOtherPanel_FocusesTheCursorEntry()
        {
            var screen = Show(focusTree: false);
            screen.RightPicker.Focus();
            Settle(screen.Window);

            screen.Window.PanelFocus!.FocusTreeCommand.Execute(null);
            Settle(screen.Window);

            Assert.Same(screen.LayerItem, screen.Focused);
            Assert.True(IsFrameOn(screen.Left));
        }

        // Tree.Focus has no default gesture. A gesture that the user sets works.
        [AvaloniaFact]
        public void Press_GestureSetForTreeFocus_FocusesTheCursorEntry()
        {
            var screen = Show(focusTree: false);
            screen.ViewModel.Shortcuts.Set("Tree.Focus", new KeyGesture(Key.T, KeyModifiers.Control));
            screen.RightPicker.Focus();
            Settle(screen.Window);

            screen.Window.Press(PhysicalKey.T, RawInputModifiers.Control);

            Assert.Same(screen.LayerItem, screen.Focused);
        }

        [AvaloniaFact]
        public void Press_EscapeInOtherPanel_FocusesTheCursorEntry()
        {
            var screen = Show();
            screen.RightPicker.Focus();
            Settle(screen.Window);

            screen.Window.Press(PhysicalKey.Escape);

            Assert.Same(screen.LayerItem, screen.Focused);
        }

        // The text box takes the first Escape. The second Escape goes back to the tree.
        [AvaloniaFact]
        public void Press_EscapeInATextBox_LeavesTheTextBoxOnly()
        {
            var screen = Show();
            var editable = new CMiX.UI.Controls.Texts.TextBoxEditable { Text = "name" };
            AddControl(screen.Right, editable);
            editable.IsEditing = true;
            Settle(screen.Window);
            Assert.IsType<TextBox>(screen.Focused);

            screen.Window.Press(PhysicalKey.Escape);

            Assert.False(editable.IsEditing);
            Assert.False(IsIn(screen.Left, screen.Focused));

            screen.Window.Press(PhysicalKey.Escape);

            Assert.Same(screen.LayerItem, screen.Focused);
        }

        // A plain text box keeps the Escape.
        [AvaloniaFact]
        public void Press_EscapeInAPlainTextBox_KeepsTheFocusInTheTextBox()
        {
            var screen = Show();
            var box = AddTextBox(screen.Right);
            box.Focus();
            Settle(screen.Window);

            screen.Window.Press(PhysicalKey.Escape);

            Assert.Same(box, screen.Focused);
        }

        // An editor that cancels on Escape and does not mark the key as handled keeps the Escape too.
        [AvaloniaFact]
        public void Press_EscapeInATextBoxThatLeavesTheFocus_DoesNotFocusTheTree()
        {
            var screen = Show();
            var box = AddTextBox(screen.Right);
            box.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape)
                    screen.RightPicker.Focus();
            };
            box.Focus();
            Settle(screen.Window);

            screen.Window.Press(PhysicalKey.Escape);

            Assert.Same(screen.RightPicker, screen.Focused);
        }

        [AvaloniaFact]
        public void Press_EscapeHandledInOtherPanel_KeepsTheFocus()
        {
            var screen = Show();
            screen.RightPicker.KeyDown += (_, e) => e.Handled = e.Key == Key.Escape;
            screen.RightPicker.Focus();
            Settle(screen.Window);

            screen.Window.Press(PhysicalKey.Escape);

            Assert.Same(screen.RightPicker, screen.Focused);
        }

        [AvaloniaFact]
        public void Press_EscapeInTheTree_KeepsTheCursorEntry()
        {
            var screen = Show();
            var cursor = screen.Tree.CursorNode;

            screen.Window.Press(PhysicalKey.Escape);

            Assert.Same(screen.LayerItem, screen.Focused);
            Assert.Same(cursor, screen.Tree.CursorNode);
        }

        // A text box at the end of the content of the panel, for the tests that need one.
        private static TextBox AddTextBox(PanelSide panel) => AddControl(panel, new TextBox { Text = "text" });

        // Adds the control to the first visible panel of the side panel.
        private static T AddControl<T>(PanelSide panel, T control) where T : Control
        {
            var host = panel.GetVisualDescendants().OfType<Panel>().First(found => found.IsEffectivelyVisible && found.Children.Count > 0 && found is StackPanel or DockPanel or Grid);
            host.Children.Add(control);
            Settle((Window)TopLevel.GetTopLevel(panel)!);
            return control;
        }

        [AvaloniaFact]
        public void Wheel_OverOtherPanel_KeepsTheFocus()
        {
            var screen = Show();
            var point = screen.Right.TranslatePoint(new Point(screen.Right.Bounds.Width / 2, screen.Right.Bounds.Height / 2), screen.Window)!.Value;

            screen.Window.MouseMove(point);
            screen.Window.MouseWheel(point, new Vector(0, -1));
            Settle(screen.Window);

            Assert.Same(screen.LayerItem, screen.Focused);
        }

        // A click on the picker gives its panel the focus.
        [AvaloniaFact]
        public void Click_ThePickerOfOtherPanel_MovesTheFocusToThatPanel()
        {
            var screen = Show();
            var picker = screen.RightPicker;
            var point = picker.TranslatePoint(new Point(picker.Bounds.Width / 2, picker.Bounds.Height / 2), screen.Window)!.Value;

            screen.Window.MouseDown(point, MouseButton.Left);
            screen.Window.MouseUp(point, MouseButton.Left);
            Settle(screen.Window);
            Assert.True(picker.IsDropDownOpen);

            screen.Window.Press(PhysicalKey.Escape, RawInputModifiers.None);
            Settle(screen.Window);

            Assert.False(picker.IsDropDownOpen);
            Assert.True(IsIn(screen.Right, screen.Focused), $"The focus is on {screen.Focused}.");
        }

        // A toggle acts on its entry only. The focus, the cursor and the selection stay on the layer entry.
        [AvaloniaFact]
        public void Click_TheToggleOfAnEntryWithoutTheFocus_KeepsTheCursorAndTheSelection()
        {
            var screen = Show();
            screen.Tree.CursorNode = screen.LayerNode;
            Settle(screen.Window);
            var other = screen.Tree.CompositionNodes()[0];
            var toggle = screen.View.Entries.EntryOf(other)!.Toggles.GetVisualDescendants().OfType<ToggleButton>()
                .First(button => button.Name == "visibilityToggle" && button.IsEffectivelyVisible);
            var before = toggle.IsChecked;
            var point = toggle.TranslatePoint(new Point(toggle.Bounds.Width / 2, toggle.Bounds.Height / 2), screen.Window)!.Value;

            screen.Window.MouseDown(point, MouseButton.Left);
            screen.Window.MouseUp(point, MouseButton.Left);
            Settle(screen.Window);

            Assert.NotEqual(before, toggle.IsChecked);
            Assert.Same(screen.LayerNode, screen.Tree.CursorNode);
            Assert.Same(screen.LayerNode, screen.Tree.SelectedNode);
            Assert.Same(screen.LayerItem, screen.Focused);
        }

        // A click on a toggle of the tree, with the focus in the other panel, keeps the cursor and the selection.
        [AvaloniaFact]
        public void Click_TheToggleOfAnEntryFromOtherPanel_KeepsTheCursorAndTheSelection()
        {
            var screen = Show();
            screen.Tree.CursorNode = screen.LayerNode;
            screen.RightPicker.Focus();
            Settle(screen.Window);
            var other = screen.Tree.CompositionNodes()[0];
            var toggle = screen.View.Entries.EntryOf(other)!.Toggles.GetVisualDescendants().OfType<ToggleButton>()
                .First(button => button.Name == "visibilityToggle" && button.IsEffectivelyVisible);
            var point = toggle.TranslatePoint(new Point(toggle.Bounds.Width / 2, toggle.Bounds.Height / 2), screen.Window)!.Value;

            screen.Window.MouseDown(point, MouseButton.Left);
            screen.Window.MouseUp(point, MouseButton.Left);
            Settle(screen.Window);

            Assert.Same(screen.LayerNode, screen.Tree.CursorNode);
            Assert.Same(screen.LayerNode, screen.Tree.SelectedNode);
        }
    }
}
