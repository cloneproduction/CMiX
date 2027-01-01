// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.Studio.Avalonia.Views.Tree;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.UI.KeyHints;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using static CMiX.Studio.Avalonia.Tests.Support.TreeTestScreen;
using Composition = CMiX.Core.Compositing.Composition;
using Echo = CMiX.Core.Texturing.Filters.Echo;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Views.Tree;

// The Tree commands of the main window, with their key bindings and the text box gate.
// Tree.Hide (H) hides or shows the target entry as a click on its eye does. Tree.ShowAll (Alt+H) shows every hidden entry as one
// undo step.
// Tree.ExpandBranch (Shift+E), Tree.CloseLevel (Q), Tree.OpenLevel (Shift+Q) and Tree.CollapseAll (Shift+Alt+E) change the open
// state of the entries only.
// List.Add (Shift+A), Tree.Menu (W) and Tree.Expand (E) act on the target entry when the focus is in the panel of the tree.
public class TreeKeyCommandsTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private sealed record HideScreen(IServiceProvider Provider, MainWindow Window, Main ViewModel, PanelProjectTree View)
    {
        public ProjectTree Tree => ViewModel.ProjectTree;
        public UndoManager Undo => Provider.GetRequiredService<UndoManager>();
        public TreeNode LayerNode(int index) => Tree.CompositionNodes()[0].Children[index];

        public int UndoSteps => UndoCounts.StepsOf(Undo);
    }

    // One composition with three layers. Every entry is open. The first layer is selected. The undo history is empty.
    private HideScreen ShowHide()
    {
        var main = TreeMainScreen.Show(windows);
        var screen = new HideScreen(main.Provider, main.Window, main.ViewModel, main.View);
        screen.Tree.Selection.SelectedNode = screen.LayerNode(0);
        Settle(main.Window);
        screen.Undo.Clear();
        return screen;
    }

    private static void Focus(HideScreen screen, TreeNode node)
    {
        screen.Tree.Selection.CursorNode = node;
        Settle(screen.Window);
        screen.View.Entries.EntryOf(node)!.Focus();
        Settle(screen.Window);
        Assert.True(screen.View.IsKeyboardFocusWithin);
    }

    private static ToggleButton EyeOf(HideScreen screen, TreeNode node) =>
        screen.View.Entries.EntryOf(node)!.Toggles.GetVisualDescendants().OfType<ToggleButton>()
            .First(button => button.Name == "visibilityToggle" && button.IsEffectivelyVisible);

    [AvaloniaFact]
    public void Press_HAfterDown_HidesTheCursorEntryAndNotTheSelectedEntry()
    {
        var screen = ShowHide();
        screen.LayerNode(0).IsExpanded = false;
        Focus(screen, screen.LayerNode(0));

        screen.Window.Press(PhysicalKey.ArrowDown);
        Assert.Same(screen.LayerNode(1), screen.Tree.Selection.CursorNode);
        screen.Window.Press(PhysicalKey.H);

        Assert.True(screen.LayerNode(1).Visibility.IsHidden);
        Assert.False(screen.LayerNode(0).Visibility.IsHidden);
        Assert.Same(screen.LayerNode(0), screen.Tree.Selection.SelectedNode);
        Assert.Equal(1, screen.UndoSteps);

        screen.Undo.Undo();

        Assert.False(screen.LayerNode(1).Visibility.IsHidden);
    }

    // The eye click and H write the same undo step and send the same wire message. The undo sends the reverse value.
    [AvaloniaFact]
    public void ToggleHideTarget_AndTheEyeClick_WriteTheSameUndoStepAndMessage()
    {
        var screen = ShowHide();
        var messenger = screen.Provider.GetRequiredService<ControlMessenger>();
        messenger.IsPeerGateClosed = false;
        var recorder = new RecordingMessageSender();
        messenger.Register(recorder);
        var clicked = screen.LayerNode(1);
        var pressed = screen.LayerNode(2);

        screen.Window.Click(EyeOf(screen, clicked));
        var clickStep = UndoCounts.LastStepOf(screen.Undo);
        var clickMessage = recorder.Sent.Last();
        Focus(screen, pressed);
        screen.Window.Press(PhysicalKey.H);
        var keyStep = UndoCounts.LastStepOf(screen.Undo);
        var keyMessage = recorder.Sent.Last();

        Assert.True(clicked.Visibility.IsHidden);
        Assert.True(pressed.Visibility.IsHidden);
        Assert.Equal(2, screen.UndoSteps);
        Assert.Equal(clickStep.GetType(), keyStep.GetType());
        Assert.Equal(clicked.Visibility.HiddenValue!.ID, ((ValueChangedUndoCommand)clickStep).ControlID);
        Assert.Equal(pressed.Visibility.HiddenValue!.ID, ((ValueChangedUndoCommand)keyStep).ControlID);
        Assert.Equal(clickMessage.GetType(), keyMessage.GetType());
        Assert.Equal(clicked.Visibility.HiddenValue.ID, ((MessageValueChanged)clickMessage).ID);
        Assert.Equal(pressed.Visibility.HiddenValue.ID, ((MessageValueChanged)keyMessage).ID);

        recorder.Sent.Clear();
        screen.Undo.Undo();

        Assert.False(pressed.Visibility.IsHidden);
        var reverse = Assert.IsType<MessageValueChanged>(Assert.Single(recorder.Sent));
        Assert.Equal(pressed.Visibility.HiddenValue.ID, reverse.ID);
    }

    [AvaloniaFact]
    public void Press_HTwice_HidesThenShowsTheEntry()
    {
        var screen = ShowHide();
        var node = screen.LayerNode(1);
        Focus(screen, node);

        screen.Window.Press(PhysicalKey.H);

        Assert.True(node.Visibility.IsHidden);

        screen.Window.Press(PhysicalKey.H);

        Assert.False(node.Visibility.IsHidden);
    }

    // ---------------------------------------------------------------- Tree.ShowAll

    [AvaloniaFact]
    public void Press_AltH_ShowsThreeHiddenEntriesInOneUndoStep()
    {
        var screen = ShowHide();
        ((Layer)screen.LayerNode(0).Item!).TextureModifierManager.Edits.AddItem(typeof(Echo));
        Settle(screen.Window);
        screen.Undo.Clear();
        var filter = screen.LayerNode(0).Children[0];
        filter.Visibility.HiddenValue!.Value = true;
        screen.LayerNode(1).Visibility.HiddenValue!.Value = true;
        screen.LayerNode(2).Visibility.HiddenValue!.Value = true;
        // A hidden entry under a closed entry also shows again.
        screen.LayerNode(0).IsExpanded = false;
        Settle(screen.Window);
        var before = screen.UndoSteps;
        Focus(screen, screen.LayerNode(1));

        screen.Window.Press(PhysicalKey.H, RawInputModifiers.Alt);

        Assert.False(filter.Visibility.IsHidden);
        Assert.False(screen.LayerNode(1).Visibility.IsHidden);
        Assert.False(screen.LayerNode(2).Visibility.IsHidden);
        Assert.Equal(before + 1, screen.UndoSteps);

        screen.Undo.Undo();

        Assert.True(filter.Visibility.IsHidden);
        Assert.True(screen.LayerNode(1).Visibility.IsHidden);
        Assert.True(screen.LayerNode(2).Visibility.IsHidden);
    }

    [AvaloniaFact]
    public void Press_AltHWithNothingHidden_AddsNoUndoStep()
    {
        var screen = ShowHide();
        Focus(screen, screen.LayerNode(1));

        screen.Window.Press(PhysicalKey.H, RawInputModifiers.Alt);

        Assert.Equal(0, screen.UndoSteps);

        screen.Tree.HideCommands.ShowAll();

        Assert.Equal(0, screen.UndoSteps);
    }

    // ---------------------------------------------------------------- gate and bindings

    [AvaloniaFact]
    public void Press_HAndAltHInATextBox_ChangeNoEntry()
    {
        var screen = ShowHide();
        screen.LayerNode(2).Visibility.HiddenValue!.Value = true;
        screen.Tree.Selection.CursorNode = screen.LayerNode(1);
        Settle(screen.Window);
        var box = screen.Window.GetVisualDescendants().OfType<TextBoxSearchTree>().First().GetVisualDescendants().OfType<TextBox>().First();
        box.Focus();
        Settle(screen.Window);
        Assert.True(box.IsFocused);
        var before = screen.UndoSteps;

        screen.Window.Press(PhysicalKey.H);
        screen.Window.Press(PhysicalKey.H, RawInputModifiers.Alt);

        Assert.False(screen.LayerNode(1).Visibility.IsHidden);
        Assert.True(screen.LayerNode(2).Visibility.IsHidden);
        Assert.Equal(before, screen.UndoSteps);
    }

    [AvaloniaFact]
    public void KeyBindings_OfTheWindow_HoldTheHideCommands()
    {
        var screen = ShowHide();

        KeyBinding For(string name) => screen.Window.KeyBindings.Single(binding => Equals(binding.Gesture, screen.ViewModel.Shortcuts[name]));

        Assert.Equal(new KeyGesture(Key.H), screen.ViewModel.Shortcuts["Tree.Hide"]);
        Assert.Equal(new KeyGesture(Key.H, KeyModifiers.Alt), screen.ViewModel.Shortcuts["Tree.ShowAll"]);
        Assert.Same(screen.Tree.HideCommands.ToggleHideTargetCommand, For("Tree.Hide").Command);
        Assert.Same(screen.Tree.HideCommands.ShowAllCommand, For("Tree.ShowAll").Command);
    }

    // ---------------------------------------------------------------- List.MoveToTop and List.MoveToBottom

    // The moved layer is selected and has the cursor.
    private static object FocusLayer(HideScreen screen, int index)
    {
        var node = screen.LayerNode(index);
        screen.Tree.Selection.SelectedNode = node;
        Settle(screen.Window);
        screen.Undo.Clear();
        Focus(screen, node);
        return node.Item!;
    }

    [AvaloniaFact]
    public void MoveItemToTopByKey_OnTheLastEntry_MovesItFirst()
    {
        var screen = ShowHide();
        var first = screen.LayerNode(0).Item;
        var moved = FocusLayer(screen, 2);
        Assert.False(screen.Tree.ItemCommands.MoveItemToBottomByKeyCommand.CanExecute(null));

        screen.Window.Press(PhysicalKey.ArrowUp, RawInputModifiers.Control | RawInputModifiers.Alt);

        Assert.Same(moved, screen.LayerNode(0).Item);
        Assert.Same(first, screen.LayerNode(1).Item);
        Assert.Same(moved, screen.Tree.Selection.SelectedNode?.Item);
        Assert.Equal(1, screen.UndoSteps);
        Assert.False(screen.Tree.ItemCommands.MoveItemToTopByKeyCommand.CanExecute(null));

        screen.Undo.Undo();

        Assert.Same(moved, screen.LayerNode(2).Item);
    }

    [AvaloniaFact]
    public void MoveItemToBottomByKey_OnTheFirstEntry_MovesItLast()
    {
        var screen = ShowHide();
        var last = screen.LayerNode(2).Item;
        var moved = FocusLayer(screen, 0);
        Assert.False(screen.Tree.ItemCommands.MoveItemToTopByKeyCommand.CanExecute(null));

        screen.Window.Press(PhysicalKey.ArrowDown, RawInputModifiers.Control | RawInputModifiers.Alt);

        Assert.Same(moved, screen.LayerNode(2).Item);
        Assert.Same(last, screen.LayerNode(1).Item);
        Assert.Same(moved, screen.Tree.Selection.SelectedNode?.Item);
        Assert.Equal(1, screen.UndoSteps);
        Assert.False(screen.Tree.ItemCommands.MoveItemToBottomByKeyCommand.CanExecute(null));

        screen.Undo.Undo();

        Assert.Same(moved, screen.LayerNode(0).Item);
    }

    [AvaloniaFact]
    public void KeyBindings_OfTheWindow_HoldTheMoveToTopAndBottomCommands()
    {
        var screen = ShowHide();

        KeyBinding For(string name) => screen.Window.KeyBindings.Single(binding => Equals(binding.Gesture, screen.ViewModel.Shortcuts[name]));

        Assert.Same(screen.Tree.ItemCommands.MoveItemToTopByKeyCommand, For("List.MoveToTop").Command);
        Assert.Same(screen.Tree.ItemCommands.MoveItemToBottomByKeyCommand, For("List.MoveToBottom").Command);
    }

    private static void AssertCursorShows(ProjectTree tree) =>
        Assert.Contains(tree.Selection.CursorNode!, tree.VisibleNodes());

    // One composition with three layers, each with an Echo filter. Every entry is open. The composition is selected.
    private (MainWindow Window, Main ViewModel, PanelProjectTree View) ShowLevels()
    {
        var (_, mainWindow, viewModel) = windows.ShowMainWindow();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)viewModel.Project.CompositionManager.ManagerData.Items[0];
        for (var i = 0; i < 3; i++)
        {
            composition.LayerManager.Edits.AddItem(typeof(Layer));
            ((Layer)composition.LayerManager.ManagerData.Items[i]).TextureModifierManager.Edits.AddItem(typeof(Echo));
        }

        TestServiceProviderFactory.Pump();
        TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
        TestServiceProviderFactory.Pump();
        var view = mainWindow.GetVisualDescendants().OfType<PanelProjectTree>().Single();
        viewModel.ProjectTree.Selection.SelectedNode = viewModel.ProjectTree.CompositionNodes()[0];
        Settle(mainWindow);
        return (mainWindow, viewModel, view);
    }

    private static void FocusTheCursorEntry(MainWindow mainWindow, PanelProjectTree view, ProjectTree tree)
    {
        view.Entries.EntryOf(tree.Selection.CursorNode!)!.Focus();
        Settle(mainWindow);
        Assert.True(view.IsKeyboardFocusWithin);
    }

    private static IEnumerable<TreeNode> EntriesWithChildren(ProjectTree tree) => TreeTestScreen.All(tree.Roots).Where(node => node.Children.Count > 0);

    [AvaloniaFact]
    public void Press_ShiftEInTheTree_OpensTheBranchOfTheCursorEntry()
    {
        var (mainWindow, viewModel, view) = ShowLevels();
        var tree = viewModel.ProjectTree;
        var composition = tree.CompositionNodes()[0];
        foreach (var node in EntriesWithChildren(tree).Where(node => node.IsOrIsUnder(composition) && !ReferenceEquals(node, composition)))
            node.IsExpanded = false;
        Settle(mainWindow);
        FocusTheCursorEntry(mainWindow, view, tree);

        mainWindow.Press(PhysicalKey.E, RawInputModifiers.Shift);

        Assert.All(TreeTestScreen.All([composition]).Where(node => node.Children.Count > 0), node => Assert.True(node.IsExpanded));
    }

    [AvaloniaFact]
    public void Press_QInTheTree_ClosesTheDeepestOpenLevel()
    {
        var (mainWindow, viewModel, view) = ShowLevels();
        var tree = viewModel.ProjectTree;
        FocusTheCursorEntry(mainWindow, view, tree);
        var before = EntriesWithChildren(tree).Count(node => node.IsExpanded);

        mainWindow.Press(PhysicalKey.Q);

        Assert.True(EntriesWithChildren(tree).Count(node => node.IsExpanded) < before);
        Assert.True(tree.CompositionNodes()[0].IsExpanded);
        AssertCursorShows(tree);
    }

    [AvaloniaFact]
    public void Press_ShiftQInTheTree_OpensTheShallowestClosedLevel()
    {
        var (mainWindow, viewModel, view) = ShowLevels();
        var tree = viewModel.ProjectTree;
        var layers = Scene.LayersOf(tree.CompositionNodes()[0]);
        foreach (var layer in layers)
            layer.IsExpanded = false;
        Settle(mainWindow);
        FocusTheCursorEntry(mainWindow, view, tree);

        mainWindow.Press(PhysicalKey.Q, RawInputModifiers.Shift);

        Assert.All(layers, layer => Assert.True(layer.IsExpanded));
    }

    [AvaloniaFact]
    public void Press_ShiftAltEInTheTree_ClosesEveryEntryAndKeepsTheCursorOnAnEntryThatShows()
    {
        var (mainWindow, viewModel, view) = ShowLevels();
        var tree = viewModel.ProjectTree;
        FocusTheCursorEntry(mainWindow, view, tree);

        mainWindow.Press(PhysicalKey.E, RawInputModifiers.Shift | RawInputModifiers.Alt);

        Assert.All(EntriesWithChildren(tree), node => Assert.False(node.IsExpanded));
        AssertCursorShows(tree);
    }

    [AvaloniaFact]
    public void Press_TheLevelKeysInATextBox_ChangeNoEntry()
    {
        var (mainWindow, viewModel, _) = ShowLevels();
        var tree = viewModel.ProjectTree;
        foreach (var layer in Scene.LayersOf(tree.CompositionNodes()[0]))
            layer.IsExpanded = false;
        Settle(mainWindow);
        var box = mainWindow.GetVisualDescendants().OfType<TextBoxSearchTree>().First().GetVisualDescendants().OfType<TextBox>().First();
        box.Focus();
        Settle(mainWindow);
        Assert.True(box.IsFocused);
        var before = EntriesWithChildren(tree).Select(node => node.IsExpanded).ToList();

        mainWindow.Press(PhysicalKey.E, RawInputModifiers.Shift | RawInputModifiers.Alt);
        mainWindow.Press(PhysicalKey.E, RawInputModifiers.Shift);
        mainWindow.Press(PhysicalKey.Q, RawInputModifiers.Shift);
        mainWindow.Press(PhysicalKey.Q);

        Assert.Equal(before, EntriesWithChildren(tree).Select(node => node.IsExpanded).ToList());
    }

    [AvaloniaFact]
    public void KeyBindings_OfTheWindow_HoldTheLevelCommands()
    {
        var (mainWindow, viewModel, _) = ShowLevels();
        var tree = viewModel.ProjectTree;

        KeyBinding For(string name) => mainWindow.KeyBindings.Single(binding => Equals(binding.Gesture, viewModel.Shortcuts[name]));

        Assert.Same(tree.OpenCommands.ExpandBranchCommand, For("Tree.ExpandBranch").Command);
        Assert.Same(tree.OpenCommands.CloseLevelCommand, For("Tree.CloseLevel").Command);
        Assert.Same(tree.OpenCommands.OpenLevelCommand, For("Tree.OpenLevel").Command);
        Assert.Same(tree.OpenCommands.CollapseAllCommand, For("Tree.CollapseAll").Command);
    }

    // The pointer on the middle of the tree, or beside it.
    private static void PointOnTree(Window window)
    {
        var view = window.GetVisualDescendants().OfType<PanelProjectTree>().Single();
        window.MouseMove(view.TranslatePoint(new Point(view.Bounds.Width / 2, view.Bounds.Height / 2), window)!.Value);
        Dispatcher.UIThread.RunJobs();
    }

    private static void PointBesideTree(Window window)
    {
        var view = window.GetVisualDescendants().OfType<PanelProjectTree>().Single();
        var right = view.TranslatePoint(new Point(view.Bounds.Width, 0), window)!.Value.X;
        window.MouseMove(new Point(right + 10, 10));
        Dispatcher.UIThread.RunJobs();
        Assert.False(view.IsPointerOver);
    }

    [AvaloniaFact]
    public void KeyBindings_OfTheWindow_HoldTheAddCommandOfTheTree()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        var add = window.KeyBindings.Single(binding => Equals(binding.Gesture, viewModel.Shortcuts["List.Add"]));

        Assert.Same(viewModel.ProjectTree.ViewCommands.AddAtTargetCommand, add.Command);
    }

    [AvaloniaFact]
    public void Press_ShiftAWithTheFocusOutsideTheTree_OpensTheAddPanelOfTheSelectedEntry()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)viewModel.Project.CompositionManager.ManagerData.Items[0];
        composition.LayerManager.Edits.AddItem(typeof(Layer));
        TestServiceProviderFactory.Pump();
        TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
        TestServiceProviderFactory.Pump();
        var layer = viewModel.ProjectTree.CompositionNodes()[0].Children[0];
        viewModel.ProjectTree.Selection.SelectedNode = layer;
        TestServiceProviderFactory.Pump();
        window.Focus();
        PointOnTree(window);

        window.Press(PhysicalKey.A, RawInputModifiers.Shift);

        // The panel opens at once, with no context menu first.
        var view = window.GetVisualDescendants().OfType<PanelProjectTree>().Single();
        TestServiceProviderFactory.Pump();
        Assert.True(view.MenuAddPanel.IsOpen);
        var items = view.MenuAddPanel.List.Groups!.SelectMany(group => group.Items).ToList();

        // It is the panel of the selected entry (a layer takes modifiers), not of the project, and it has the title Add.
        Assert.Contains(items, item => item.TypeLabel == "Modifier");
        Assert.Equal("Add", view.MenuAddPanel.ShownTitle);
        Assert.All(items, item => Assert.True(view.MenuAddPanel.List.EntryOf(item)!.IsVisible));
        view.MenuAddPanel.Close();
    }

    [AvaloniaFact]
    public void Press_ShiftAWithTheFocusInAnotherPanel_DoesNothing()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        TestServiceProviderFactory.Pump();
        viewModel.ProjectTree.Selection.SelectedNode = null;
        var before = viewModel.Project.CompositionManager.ManagerData.Items.Count;
        window.PanelFocus!.FocusPanel(TestServiceProviderFactory.SidePanelsFromLeftToRight(window)[1]);
        PointBesideTree(window);

        window.Press(PhysicalKey.A, RawInputModifiers.Shift);

        Assert.Equal(before, viewModel.Project.CompositionManager.ManagerData.Items.Count);
        Assert.False(window.GetVisualDescendants().OfType<PanelProjectTree>().Single().MenuAddPanel.IsOpen);
    }

    [AvaloniaFact]
    public void Press_ShiftAOverAnEmptyTree_OpensThePanelOfTheProjectAndAddsNothing()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        TestServiceProviderFactory.Pump();
        viewModel.ProjectTree.Selection.SelectedNode = null;
        var before = viewModel.Project.CompositionManager.ManagerData.Items.Count;
        window.Focus();
        PointOnTree(window);

        window.Press(PhysicalKey.A, RawInputModifiers.Shift);
        TestServiceProviderFactory.Pump();

        var view = window.GetVisualDescendants().OfType<PanelProjectTree>().Single();
        Assert.Equal(before, viewModel.Project.CompositionManager.ManagerData.Items.Count);
        Assert.True(view.MenuAddPanel.IsOpen);
        Assert.Equal(["Group", "Scene"], view.MenuAddPanel.List.Groups!.SelectMany(group => group.Items).Where(item => item.TypeLabel == "Composable").Select(item => item.Text));
        view.MenuAddPanel.Close();
    }

    // The menu of the tree, and the texts that it shows.
    private static (ContextMenu? Menu, IReadOnlyList<string> Texts) MenuOf(Window window)
    {
        var menu = window.GetVisualDescendants().OfType<PanelProjectTree>().Single().Menu;
        var texts = menu?.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text ?? "").ToList() ?? [];
        return (menu, texts);
    }

    [AvaloniaFact]
    public void KeyBindings_OfTheWindow_HoldTheMenuCommandOfTheTreeOnW()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        var menu = window.KeyBindings.Single(binding => Equals(binding.Gesture, viewModel.Shortcuts["Tree.Menu"]));

        Assert.Equal(new KeyGesture(Key.W), viewModel.Shortcuts["Tree.Menu"]);
        Assert.Same(viewModel.ProjectTree.ViewCommands.OpenMenuAtTargetCommand, menu.Command);
    }

    [AvaloniaFact]
    public void KeyBindings_OfTheWindow_HoldTheExpandCommandOfTheTree()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        var expand = window.KeyBindings.Single(binding => Equals(binding.Gesture, viewModel.Shortcuts["Tree.Expand"]));

        Assert.Same(viewModel.ProjectTree.OpenCommands.ToggleExpandTargetCommand, expand.Command);
    }

    [AvaloniaFact]
    public void Press_WOverTheTree_OpensTheMenuOfTheSelectedEntry()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)viewModel.Project.CompositionManager.ManagerData.Items[0];
        composition.LayerManager.Edits.AddItem(typeof(Layer));
        TestServiceProviderFactory.Pump();
        TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
        TestServiceProviderFactory.Pump();
        var layer = viewModel.ProjectTree.CompositionNodes()[0].Children[0];
        viewModel.ProjectTree.Selection.SelectedNode = layer;
        TestServiceProviderFactory.Pump();
        window.Focus();
        PointOnTree(window);

        window.Press(PhysicalKey.W, RawInputModifiers.None);
        TestServiceProviderFactory.Pump();

        var (menu, texts) = MenuOf(window);
        Assert.True(menu?.IsOpen);
        Assert.Contains(layer.Header, texts);
        menu!.Close();
    }

    [AvaloniaFact]
    public void Press_WOverTheTreeWithNothingSelected_OpensTheMenuOfTheProject()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        TestServiceProviderFactory.Pump();
        viewModel.ProjectTree.Selection.SelectedNode = null;
        window.Focus();
        PointOnTree(window);

        window.Press(PhysicalKey.W, RawInputModifiers.None);
        TestServiceProviderFactory.Pump();

        var (menu, texts) = MenuOf(window);
        Assert.True(menu?.IsOpen);
        Assert.Contains("Project", texts);
        menu!.Close();
    }

    [AvaloniaFact]
    public void Press_WWithTheFocusInAnotherPanel_OpensNoMenu()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        TestServiceProviderFactory.Pump();
        window.PanelFocus!.FocusPanel(TestServiceProviderFactory.SidePanelsFromLeftToRight(window)[1]);
        PointBesideTree(window);

        window.Press(PhysicalKey.W, RawInputModifiers.None);
        TestServiceProviderFactory.Pump();

        Assert.NotEqual(true, MenuOf(window).Menu?.IsOpen);
    }

    // The key is a plain letter: in a name box it types the letter and opens no menu.
    [AvaloniaFact]
    public void Press_WInANameBoxOverTheTree_OpensNoMenu()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        TestServiceProviderFactory.Pump();
        var node = viewModel.ProjectTree.CompositionNodes()[0];
        viewModel.ProjectTree.Selection.SelectedNode = node;
        TestServiceProviderFactory.Pump();
        PointOnTree(window);
        Assert.True(viewModel.ProjectTree.ItemCommands.RenameSelectedByKeyCommand.CanExecute(null));
        viewModel.ProjectTree.ItemCommands.RenameSelectedByKeyCommand.Execute(null);
        TestServiceProviderFactory.Pump();
        Assert.IsAssignableFrom<TextBox>(window.FocusManager!.GetFocusedElement());

        window.Press(PhysicalKey.W, RawInputModifiers.None);
        TestServiceProviderFactory.Pump();

        Assert.NotEqual(true, MenuOf(window).Menu?.IsOpen);
    }

    [AvaloniaFact]
    public void Press_EOverTheTree_CollapsesAndExpandsTheSelectedEntry()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        ((Composition)viewModel.Project.CompositionManager.ManagerData.Items[0]).LayerManager.Edits.AddItem(typeof(Layer));
        TestServiceProviderFactory.Pump();
        TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
        var node = viewModel.ProjectTree.CompositionNodes()[0];
        viewModel.ProjectTree.Selection.SelectedNode = node;
        TestServiceProviderFactory.Pump();
        window.Focus();
        PointOnTree(window);
        Assert.True(node.IsExpanded);

        window.Press(PhysicalKey.E, RawInputModifiers.None);
        Assert.False(node.IsExpanded);

        window.Press(PhysicalKey.E, RawInputModifiers.None);
        Assert.True(node.IsExpanded);
    }

    [AvaloniaFact]
    public void Press_EWithTheFocusInAnotherPanel_ChangesNothing()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        TestServiceProviderFactory.Pump();
        TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
        var node = viewModel.ProjectTree.CompositionNodes()[0];
        viewModel.ProjectTree.Selection.SelectedNode = node;
        TestServiceProviderFactory.Pump();
        window.PanelFocus!.FocusPanel(TestServiceProviderFactory.SidePanelsFromLeftToRight(window)[1]);
        PointBesideTree(window);

        window.Press(PhysicalKey.E, RawInputModifiers.None);

        Assert.True(node.IsExpanded);
    }

    // E and Shift+A are letters: in a name box they type the letter and do nothing else.
    [AvaloniaFact]
    public void Press_EOrShiftAInANameBoxOverTheTree_DoesNothingElse()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        TestServiceProviderFactory.Pump();
        TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
        var node = viewModel.ProjectTree.CompositionNodes()[0];
        viewModel.ProjectTree.Selection.SelectedNode = node;
        TestServiceProviderFactory.Pump();
        PointOnTree(window);
        Assert.True(viewModel.ProjectTree.ItemCommands.RenameSelectedByKeyCommand.CanExecute(null));
        viewModel.ProjectTree.ItemCommands.RenameSelectedByKeyCommand.Execute(null);
        TestServiceProviderFactory.Pump();
        Assert.IsAssignableFrom<TextBox>(window.FocusManager!.GetFocusedElement());

        window.Press(PhysicalKey.E, RawInputModifiers.None);
        window.Press(PhysicalKey.A, RawInputModifiers.Shift);

        Assert.True(node.IsExpanded);
        Assert.False(window.GetVisualDescendants().OfType<PanelProjectTree>().Single().MenuAddPanel.IsOpen);
    }

    [AvaloniaFact]
    public void Set_AnotherGestureForTreeAdd_ReplacesShiftA()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        TestServiceProviderFactory.Pump();
        viewModel.ProjectTree.Selection.SelectedNode = viewModel.ProjectTree.CompositionNodes()[0];
        viewModel.Shortcuts.Set("List.Add", new KeyGesture(Key.N, KeyModifiers.Control | KeyModifiers.Shift));
        TestServiceProviderFactory.Pump();
        window.Focus();
        PointOnTree(window);
        var view = window.GetVisualDescendants().OfType<PanelProjectTree>().Single();

        window.Press(PhysicalKey.A, RawInputModifiers.Shift);
        TestServiceProviderFactory.Pump();
        Assert.False(view.MenuAddPanel.IsOpen);

        window.Press(PhysicalKey.N, RawInputModifiers.Control | RawInputModifiers.Shift);
        TestServiceProviderFactory.Pump();
        Assert.True(view.MenuAddPanel.IsOpen);
        view.MenuAddPanel.Close();
    }

    // The focus is on a slider in the inspector. The pointer is over the slider. The first layer is selected.
    private HideScreen ShowWithTheFocusOnASlider(out Slider slider)
    {
        var screen = ShowHide();
        slider = new Slider { Focusable = true };
        AddToTheInspector(screen, slider);
        screen.Window.Hover(slider);
        slider.Focus();
        Settle(screen.Window);
        Assert.True(slider.IsKeyboardFocusWithin);
        Assert.False(screen.View.IsKeyboardFocusWithin);
        return screen;
    }

    // The inspector is the right panel.
    private static void AddToTheInspector(HideScreen screen, Control control)
    {
        TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Inspector, PanelSidePosition.Right);
        Settle(screen.Window);
        control.Width = 80;
        control.HorizontalAlignment = HorizontalAlignment.Right;
        control.VerticalAlignment = VerticalAlignment.Bottom;
        var inspector = screen.Window.GetVisualDescendants().OfType<PanelSide>().First(side => side.Choice == PanelChoice.Inspector);
        inspector.GetVisualDescendants().OfType<Panel>().First(panel => panel.IsEffectivelyVisible).Children.Add(control);
        Settle(screen.Window);
    }

    [AvaloniaFact]
    public void ShiftA_FocusInTheInspectorPointerOverTheTree_OpensTheMenu()
    {
        var screen = ShowWithTheFocusOnASlider(out _);
        PointOnTree(screen.Window);
        Assert.Contains(KeyHintPointer.GetContent(screen.Window)!.Hints, hint => hint.Words == "add");

        screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
        Settle(screen.Window);

        Assert.True(screen.View.MenuAddPanel.IsOpen);
        screen.View.MenuAddPanel.Close();
    }

    [AvaloniaFact]
    public void ShiftA_FocusInTheInspectorPointerBesideTheTree_OpensNoMenu()
    {
        var screen = ShowWithTheFocusOnASlider(out _);
        PointBesideTree(screen.Window);

        screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);

        Assert.False(screen.View.MenuAddPanel.IsOpen);
    }

    [AvaloniaFact]
    public void Press_DeleteOverTheTreeAfterASlider_RemovesTheCurrentRow()
    {
        var screen = ShowWithTheFocusOnASlider(out _);
        var layers = screen.Tree.CompositionNodes()[0].Children.ToArray();
        PointOnTree(screen.Window);

        screen.Window.Press(PhysicalKey.Delete);
        Settle(screen.Window);

        Assert.Equal(layers.Skip(1), screen.Tree.CompositionNodes()[0].Children);
        Assert.Equal(1, screen.UndoSteps);
    }

    [AvaloniaFact]
    public void Press_TheTreeKeysWithTheFocusAndThePointerInTheInspector_ChangeNoEntry()
    {
        var screen = ShowWithTheFocusOnASlider(out _);
        var layers = screen.Tree.CompositionNodes()[0].Children.ToArray();

        screen.Window.Press(PhysicalKey.Delete);
        screen.Window.Press(PhysicalKey.D, RawInputModifiers.Shift);
        screen.Window.Press(PhysicalKey.H);
        Settle(screen.Window);

        Assert.Equal(layers, screen.Tree.CompositionNodes()[0].Children);
        Assert.Equal(0, screen.UndoSteps);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void ShiftA_FocusInATextBox_OpensNoMenu(bool isTheSearchField)
    {
        var screen = ShowHide();
        var box = new TextBox();
        AddToTheInspector(screen, box);
        if (isTheSearchField)
            box = screen.Window.GetVisualDescendants().OfType<TextBoxSearchTree>().First().GetVisualDescendants().OfType<TextBox>().First();
        box.Focus();
        PointOnTree(screen.Window);

        screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
        screen.Window.KeyTextInput("A");
        Settle(screen.Window);

        Assert.False(screen.View.MenuAddPanel.IsOpen);
        Assert.Equal("A", box.Text);
    }

    // The menu of the tree has the focus. The pointer stays over the tree.
    [AvaloniaFact]
    public void Press_TheTreeKeysWithTheMenuOfTheTreeOpen_ChangeNoEntry()
    {
        var screen = ShowHide();
        var layers = screen.Tree.CompositionNodes()[0].Children.ToArray();
        Focus(screen, layers[0]);
        PointOnTree(screen.Window);
        screen.Window.Press(PhysicalKey.W);
        Assert.True(screen.View.Menu?.IsOpen);

        screen.Window.Press(PhysicalKey.Delete);
        screen.Window.Press(PhysicalKey.D, RawInputModifiers.Shift);
        screen.Window.Press(PhysicalKey.H);
        screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);

        Assert.False(screen.View.MenuAddPanel.IsOpen);
        Assert.Equal(layers, screen.Tree.CompositionNodes()[0].Children);
        Assert.Equal(0, screen.UndoSteps);
        screen.View.Menu?.Close();
    }

    [AvaloniaFact]
    public void Press_WWithTwoTrees_OpensTheMenuOfTheTreeWithTheFocus()
    {
        var screen = ShowHide();
        var left = screen.View;
        TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Tree, PanelSidePosition.Right);
        Settle(screen.Window);
        var right = screen.Window.GetVisualDescendants().OfType<PanelProjectTree>().Single(view => !ReferenceEquals(view, left));
        screen.Window.Hover(left.Entries.EntryOf(screen.LayerNode(0))!);
        screen.Window.Hover(right.Entries.EntryOf(screen.LayerNode(0))!);
        Assert.True(right.IsKeyboardFocusWithin);

        screen.Window.Press(PhysicalKey.W);

        Assert.True(right.Menu?.IsOpen);
        Assert.NotEqual(true, left.Menu?.IsOpen);
        right.Menu!.Close();
    }

    // The popup leaves the focus on the slider.
    [AvaloniaFact]
    public void ShiftA_APopupIsOpenAndTheFocusIsInTheInspector_OpensNoMenu()
    {
        var screen = ShowWithTheFocusOnASlider(out var slider);
        var flyout = new Flyout { Content = new TextBlock { Text = "Card" }, ShowMode = FlyoutShowMode.Transient };
        PopupClose.SetClosesOnPointerAway(flyout, false);
        PopupAnchoring.Use(flyout, PopupPlace.UnderButton, PopupAnchor.Button(slider));
        flyout.ShowAt(slider);
        Settle(screen.Window);
        slider.Focus();
        PointOnTree(screen.Window);
        Assert.True(flyout.IsOpen);

        screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
        Assert.False(screen.View.MenuAddPanel.IsOpen);

        // The first move after the close gives the keys to the tree.
        flyout.Hide();
        Settle(screen.Window);
        PointOnTree(screen.Window);
        screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
        Settle(screen.Window);
        Assert.True(screen.View.MenuAddPanel.IsOpen);
        screen.View.MenuAddPanel.Close();
    }
}
