// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Tree;
using Xunit;
using Blur = CMiX.Core.Texturing.Filters.Blur;
using Entity = CMiX.Core.Entities.Entity;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Keyboard;

// A focus that goes away comes back to the current item of the active panel, so the next key always works.
public class PanelFocusCycleLostFocusTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly TempFolder temp = TempFolder.Create("focus-after-drop");
    private TreeMainScreen screen = null!;

    public void Dispose()
    {
        screen.View.Menu?.Close();
        screen.View.MenuAddPanel.Close();
        windows.Dispose();
        temp.Dispose();
        Dispatcher.UIThread.RunJobs();
    }

    // The tree is on the left and the inspector on the right. The middle scene of three is selected and has the focus.
    private void Show()
    {
        screen = TreeMainScreen.Show(windows, panel: PanelChoice.Tree,
            fill: composition => ((CMiX.Core.Compositing.Layer)composition.LayerManager.ManagerData.Items[0]).ModelEntityManager.Edits.AddItem(typeof(Entity)));
        TestServiceProviderFactory.ShowChoice(screen.Window, PanelChoice.Inspector, PanelSidePosition.Right);
        screen.Tree.Selection.SelectedNode = screen.LayerNode(1);
        screen.Tree.Inspector.Inspect(screen.LayerNode(1));
        screen.Window.Settle();
        RowOf(screen.LayerNode(1)).Focus();
        screen.Window.Settle();
    }

    private IInputElement? Focused => screen.Window.FocusManager!.GetFocusedElement();

    private EntryTree RowOf(TreeNode node) => screen.View.Entries.EntryOf(node)!;

    private PanelSide SideOf(PanelChoice choice) =>
        screen.Window.GetVisualDescendants().OfType<PanelSide>().First(side => side.Choice == choice);

    private TextBox Search =>
        screen.View.MenuAddPanel.List.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "PART_Search");

    private void OpenAdd()
    {
        screen.Window.Hover(RowOf(screen.LayerNode(1)));
        screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
        Assert.True(screen.View.MenuAddPanel.IsOpen);
    }

    private void Pick(string text)
    {
        Search.Text = text;
        screen.Window.Settle();
        screen.Window.Press(PhysicalKey.Enter);
    }

    private void Add()
    {
        OpenAdd();
        Pick("blur");
    }

    private void ClickInTheRowMenu(string word)
    {
        screen.Window.Press(PhysicalKey.W);
        var entry = screen.View.Menu!.GetVisualDescendants().OfType<MenuItem>()
            .First(item => item.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == word));
        screen.Window.Click(entry);
    }

    private void DropAFile()
    {
        var file = (IStorageItem)screen.Window.StorageProvider.TryGetFileFromPathAsync(new Uri(temp.File("one.png"))).GetAwaiter().GetResult()!;
        var data = new DataObject();
        data.Set(DataFormats.Files, new[] { file });
        var point = screen.Window.CenterOf(RowOf(screen.LayerNode(1)));
        foreach (var type in new[] { RawDragEventType.DragEnter, RawDragEventType.DragOver, RawDragEventType.Drop })
            screen.Window.DragDrop(point, type, data, DragDropEffects.Copy);
    }

    private void Run(string action)
    {
        var window = screen.Window;
        switch (action)
        {
            case "add, Enter":
                Add();
                break;
            case "add, click":
                OpenAdd();
                window.Click(PanelAddEntries.Reveal(window, screen.View.MenuAddPanel, "Blur"));
                break;
            case "add, Escape":
                OpenAdd();
                window.Press(PhysicalKey.Escape);
                break;
            case "add, undo":
                Add();
                window.Press(PhysicalKey.Z, RawInputModifiers.Control);
                break;
            case "existing entity":
                OpenAdd();
                Pick("existing entity");
                window.Press(PhysicalKey.Enter);
                break;
            case "duplicate":
                window.Press(PhysicalKey.D, RawInputModifiers.Shift);
                break;
            case "delete":
                window.Press(PhysicalKey.Delete);
                break;
            case "delete, undo":
                window.Press(PhysicalKey.Delete);
                window.Press(PhysicalKey.Z, RawInputModifiers.Control);
                break;
            case "move":
                window.Press(PhysicalKey.ArrowDown, RawInputModifiers.Alt);
                break;
            case "group":
                window.Press(PhysicalKey.G, RawInputModifiers.Control);
                break;
            case "group, undo":
                window.Press(PhysicalKey.G, RawInputModifiers.Control);
                window.Press(PhysicalKey.Z, RawInputModifiers.Control);
                break;
            case "row menu, Escape":
                window.Press(PhysicalKey.W);
                Assert.True(screen.View.Menu!.IsOpen);
                window.Press(PhysicalKey.Escape);
                break;
            case "row menu, Duplicate":
                ClickInTheRowMenu("Duplicate");
                break;
            case "row menu, Delete":
                ClickInTheRowMenu("Delete");
                break;
            case "rename, Enter":
                window.Press(PhysicalKey.R, RawInputModifiers.Control);
                Assert.IsType<TextBox>(Focused);
                window.Press(PhysicalKey.Enter);
                break;
            case "rename, Escape":
                window.Press(PhysicalKey.R, RawInputModifiers.Control);
                Assert.IsType<TextBox>(Focused);
                window.Press(PhysicalKey.Escape);
                break;
            case "close level":
                window.Press(PhysicalKey.Q);
                break;
            case "collapse all":
                // A second root, so the cursor has a place to go.
                screen.ViewModel.Project.CompositionManager.Edits.AddItem(typeof(Blur));
                TestServiceProviderFactory.Pump();
                window.Press(PhysicalKey.E, RawInputModifiers.Shift | RawInputModifiers.Alt);
                break;
            case "grab":
                window.Press(PhysicalKey.G);
                window.Press(PhysicalKey.ArrowDown);
                window.Press(PhysicalKey.Enter);
                break;
            case "a peer removes the row":
                screen.Composition.LayerManager.Edits.RemoveItem(screen.Layer(1));
                break;
            case "file drop":
                DropAFile();
                break;
            case "add from the inspector":
                screen.Layer(1).TextureModifierManager.Edits.AddItem(typeof(Blur));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, null);
        }

        window.Settle();
        TestServiceProviderFactory.Pump();
        window.Settle();
    }

    [AvaloniaTheory]
    [InlineData("add, Enter")]
    [InlineData("add, click")]
    [InlineData("add, Escape")]
    [InlineData("add, undo")]
    [InlineData("existing entity")]
    [InlineData("duplicate")]
    [InlineData("delete")]
    [InlineData("delete, undo")]
    [InlineData("move")]
    [InlineData("group")]
    [InlineData("group, undo")]
    [InlineData("row menu, Escape")]
    [InlineData("row menu, Duplicate")]
    [InlineData("row menu, Delete")]
    [InlineData("rename, Enter")]
    [InlineData("rename, Escape")]
    [InlineData("close level")]
    [InlineData("collapse all")]
    [InlineData("grab")]
    [InlineData("a peer removes the row")]
    [InlineData("file drop")]
    [InlineData("add from the inspector")]
    public void Action_InTheTree_KeepsTheArrowKeys(string action)
    {
        Show();

        Run(action);

        Assert.IsType<EntryTree>(Focused);
        AssertTheArrowsMove();
    }

    // Down moves the cursor, else the cursor is on the last row and Up moves it.
    private void AssertTheArrowsMove()
    {
        var cursor = screen.Tree.Selection.CursorNode;
        screen.Window.Press(PhysicalKey.ArrowDown);
        if (ReferenceEquals(cursor, screen.Tree.Selection.CursorNode))
            screen.Window.Press(PhysicalKey.ArrowUp);
        Assert.NotSame(cursor, screen.Tree.Selection.CursorNode);
    }

    [AvaloniaFact]
    public void Add_FocusInTheRows_FocusesTheNewRow()
    {
        Show();

        Run("add, Enter");

        Assert.IsType<Blur>(screen.Tree.Selection.SelectedNode!.Item);
        Assert.Same(RowOf(screen.Tree.Selection.SelectedNode), Focused);
    }

    [AvaloniaFact]
    public void PeerSelects_FocusInTheInspector_KeepsTheFocus()
    {
        Show();
        screen.Window.PanelFocus!.FocusPanel(SideOf(PanelChoice.Inspector));
        screen.Window.Settle();
        var before = Focused;
        Assert.True(SideOf(PanelChoice.Inspector).IsKeyboardFocusWithin);

        screen.Composition.LayerManager.SelectedItem = screen.Layer(2);
        TestServiceProviderFactory.Pump();
        screen.Window.Settle();

        Assert.Same(before, Focused);
    }

    [AvaloniaFact]
    public void Execute_NewProject_FocusesTheTree()
    {
        Show();

        screen.ViewModel.ProjectFile.NewProjectCommand.Execute(null);
        TestServiceProviderFactory.Pump();
        screen.Window.Settle();

        Assert.True(screen.View.IsKeyboardFocusWithin);
    }

    [AvaloniaFact]
    public void CloseMenu_TwoTimes_GivesTheFocusBackEachTime()
    {
        Show();

        for (var i = 0; i < 2; i++)
        {
            Run("add, Escape");
            Assert.Same(RowOf(screen.LayerNode(1)), Focused);
        }
    }

    [AvaloniaFact]
    public void LostFocus_WithPreferencesInFront_TakesNothing()
    {
        Show();
        screen.ViewModel.MainMenu.Preferences.OpenPageCommand.Execute(PreferencesPage.Keymap);
        screen.Window.Settle();
        TestWindows.PreferencesOf(screen.Window)!.Activate();
        screen.Window.FocusManager!.ClearFocus();
        screen.Window.Settle();

        Assert.False(screen.View.IsKeyboardFocusWithin);

        TestWindows.PreferencesOf(screen.Window)!.Close();
        screen.Window.Activate();
        screen.Window.Settle();

        Assert.Same(RowOf(screen.LayerNode(1)), Focused);
    }

    [AvaloniaFact]
    public void Add_ToAnEmptyTree_FocusesTheNewRow()
    {
        Show();
        screen.Tree.Selection.SelectedNode = screen.CompositionNode;
        screen.Window.Settle();
        screen.Window.Press(PhysicalKey.Delete);
        Assert.Empty(screen.Tree.Roots);
        Assert.Same(screen.View.Scroller, Focused);

        screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
        Pick("blur");
        screen.Window.Settle();

        Assert.Same(RowOf(Assert.Single(screen.Tree.Roots)), Focused);
        Assert.False(screen.View.Scroller.Focusable);
    }

    [AvaloniaFact]
    public void Escape_AddMenuOfATreeThatWasEmpty_FocusesTheRow()
    {
        Show();
        screen.Tree.Selection.SelectedNode = screen.CompositionNode;
        screen.Window.Settle();
        screen.Window.Press(PhysicalKey.Delete);
        screen.Window.Press(PhysicalKey.A, RawInputModifiers.Shift);
        screen.ViewModel.Project.CompositionManager.Edits.AddItem(typeof(Blur));
        TestServiceProviderFactory.Pump();
        screen.Window.Settle();

        screen.Window.Press(PhysicalKey.Escape);
        screen.Window.Settle();

        Assert.Same(RowOf(Assert.Single(screen.Tree.Roots)), Focused);
    }

    // Every control of the panel is off, so there is nothing to focus.
    [AvaloniaFact]
    public void LostFocus_APanelWithNoTarget_KeepsThePanelActive()
    {
        Show();
        var side = SideOf(PanelChoice.Inspector);
        side.IsEnabled = false;
        screen.Window.PanelFocus!.FocusPanel(side);
        screen.Window.FocusManager!.ClearFocus();
        screen.Window.Settle();

        Assert.Null(Focused);
        Assert.Contains("active", side.Classes);
    }

    // The name box of the inspector ends its edit. The next letter must not type into another text box.
    [AvaloniaFact]
    public void LostFocus_AfterATextBox_FocusesNoTextBox()
    {
        Show();
        var name = SideOf(PanelChoice.Inspector).GetVisualDescendants().OfType<CMiX.UI.Controls.Texts.TextBoxEditable>().First();
        name.IsEditing = true;
        screen.Window.Settle();
        Assert.IsType<TextBox>(Focused);

        screen.Window.Press(PhysicalKey.Escape);
        screen.Window.FocusManager!.ClearFocus();
        screen.Window.Settle();

        Assert.IsNotType<TextBox>(Focused);
        Assert.Contains("active", SideOf(PanelChoice.Inspector).Classes);
    }

    // The filter takes away the focused row, so the focus goes to the cursor row, the first match.
    [AvaloniaFact]
    public void Search_AFocusedRowThatHides_FocusesTheCursorRow()
    {
        Show();
        ((IPrefab)screen.LayerNode(2).Item!).Name.Value = "Trail";
        screen.Window.Settle();

        screen.Tree.Search.SearchText = "Trail";
        screen.Window.Settle();

        Assert.Same(screen.LayerNode(2), screen.Tree.Selection.CursorNode);
        Assert.Same(RowOf(screen.LayerNode(2)), Focused);
    }
}
