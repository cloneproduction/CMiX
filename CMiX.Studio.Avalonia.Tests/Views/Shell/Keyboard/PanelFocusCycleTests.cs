using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Areas;
using CMiX.UI.Areas.Tree;
using CMiX.UI.Positioning;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeTestScreen;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Keyboard;

// No key changes the panel. A press in a panel gives it the focus. The panels are in the reading order of the area tree.
public class PanelFocusCycleTests : IDisposable
{
    private sealed record Scene(CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow Window, Main ViewModel, PanelSide Left, PanelSide Right)
    {
        public ProjectTree Tree => ViewModel.ProjectTree;
        public PanelProjectTree View => Left.GetVisualDescendants().OfType<PanelProjectTree>().Single();
        public TreeNode LayerNode => Tree.CompositionNodes()[0].Children[0];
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
        screen.Tree.Selection.SelectedNode = screen.LayerNode;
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
        ReferenceEquals(panel.FindControl<BorderPositioned>("surface")!.BorderBrush, panel.FindResource("OutlineActiveBrush"));

    [AvaloniaFact]
    public void Panels_OfTheMainWindow_AreTheTempoStripAndTheTwoSidePanels()
    {
        var screen = Show();

        Assert.Equal([PanelChoice.Tempo, screen.Left.Choice, screen.Right.Choice], screen.Window.PanelFocus!.Panels().Select(panel => panel.Choice));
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
            .ToList();

        Assert.True(expected.Count >= 3);
        Assert.Equal(expected, screen.Window.PanelFocus!.Panels());
    }

    // A press on an empty place of the bar. The inspector is empty, so it has no current item.
    [AvaloniaFact]
    public void Press_OnTheSurfaceOfAPanel_MakesItActive()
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

        Assert.False(IsIn(screen.Left, screen.Focused));
        Assert.True(IsFrameOn(screen.Right));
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

    // Tab goes around in its panel. Escape and Ctrl+Tab do not go to the tree.
    [AvaloniaTheory]
    [InlineData(PhysicalKey.Escape, RawInputModifiers.None)]
    [InlineData(PhysicalKey.Tab, RawInputModifiers.None)]
    [InlineData(PhysicalKey.Tab, RawInputModifiers.Shift)]
    [InlineData(PhysicalKey.Tab, RawInputModifiers.Control)]
    [InlineData(PhysicalKey.Tab, RawInputModifiers.Control | RawInputModifiers.Shift)]
    public void Press_AKeyThatLeavesAControl_StaysInThePanel(PhysicalKey key, RawInputModifiers modifiers)
    {
        var screen = Show();
        screen.RightPicker.Focus();
        Settle(screen.Window);

        for (var i = 0; i < 20; i++)
        {
            screen.Window.Press(key, modifiers);
            Assert.True(IsIn(screen.Right, screen.Focused), $"The focus is on {screen.Focused}.");
        }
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

    [AvaloniaFact]
    public void Press_EscapeInTheTree_KeepsTheCursorEntry()
    {
        var screen = Show();
        var cursor = screen.Tree.Selection.CursorNode;

        screen.Window.Press(PhysicalKey.Escape);

        Assert.Same(screen.LayerItem, screen.Focused);
        Assert.Same(cursor, screen.Tree.Selection.CursorNode);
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
        screen.Tree.Selection.CursorNode = screen.LayerNode;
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
        Assert.Same(screen.LayerNode, screen.Tree.Selection.CursorNode);
        Assert.Same(screen.LayerNode, screen.Tree.Selection.SelectedNode);
        Assert.Same(screen.LayerItem, screen.Focused);
    }

    // A click on a toggle of the tree, with the focus in the other panel, keeps the cursor and the selection.
    [AvaloniaFact]
    public void Click_TheToggleOfAnEntryFromOtherPanel_KeepsTheCursorAndTheSelection()
    {
        var screen = Show();
        screen.Tree.Selection.CursorNode = screen.LayerNode;
        screen.RightPicker.Focus();
        Settle(screen.Window);
        var other = screen.Tree.CompositionNodes()[0];
        var toggle = screen.View.Entries.EntryOf(other)!.Toggles.GetVisualDescendants().OfType<ToggleButton>()
            .First(button => button.Name == "visibilityToggle" && button.IsEffectivelyVisible);
        var point = toggle.TranslatePoint(new Point(toggle.Bounds.Width / 2, toggle.Bounds.Height / 2), screen.Window)!.Value;

        screen.Window.MouseDown(point, MouseButton.Left);
        screen.Window.MouseUp(point, MouseButton.Left);
        Settle(screen.Window);

        Assert.Same(screen.LayerNode, screen.Tree.Selection.CursorNode);
        Assert.Same(screen.LayerNode, screen.Tree.Selection.SelectedNode);
    }
}
