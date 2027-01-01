// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Shell.Projects;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Areas;
using CMiX.UI.Search;
using HanumanInstitute.MvvmDialogs;
using HanumanInstitute.MvvmDialogs.Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Windows;

// The keys of the main window while the start page shows, and right after it closes.
public class MainWindowStartPageKeyTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly TempFolder temp = TempFolder.Create("startpagekeys");

    public void Dispose()
    {
        windows.Dispose();
        temp.Dispose();
    }

    private static void Toggle(MainWindow window)
    {
        ((Main)window.DataContext!).StartPage.ToggleCommand.Execute(null);
        window.Settle();
    }

    private static PanelStartPage PageOf(Window window) => window.GetVisualDescendants().OfType<PanelStartPage>().Single();

    [AvaloniaFact]
    public void Press_CtrlN_MakesAnEmptyProjectAndClosesThePage()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.ProjectFile.ProjectPath = temp.File("open.cmix", "");
        Toggle(window);

        window.Press(PhysicalKey.N, RawInputModifiers.Control);

        Assert.False(viewModel.StartPage.IsOpen);
        Assert.Null(viewModel.ProjectFile.ProjectPath);
    }

    // A cancelled dialog changes nothing, so the page stays.
    [AvaloniaTheory]
    [InlineData(PhysicalKey.O, RawInputModifiers.Control)]
    [InlineData(PhysicalKey.S, RawInputModifiers.Control)]
    [InlineData(PhysicalKey.S, RawInputModifiers.Control | RawInputModifiers.Shift)]
    public void Press_AKeyOfTheFile_RunsOnThePageAndAfterIt(PhysicalKey key, RawInputModifiers modifiers)
    {
        var dialogs = new FakeFileDialogManager(null);
        var (_, window, viewModel) = windows.ShowMainWindow(services => services.AddSingleton<IDialogService>(_ => new DialogService(dialogs)));
        Toggle(window);

        window.Press(key, modifiers);
        Assert.Equal(1, dialogs.TimesShown);
        Assert.True(viewModel.StartPage.IsOpen);

        Toggle(window);
        window.Press(key, modifiers);
        Assert.Equal(2, dialogs.TimesShown);
    }

    [AvaloniaFact]
    public void Press_CtrlZAndCtrlShiftZ_RunOnlyAfterThePageCloses()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var items = viewModel.Project.CompositionManager.ManagerData.Items;
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        window.Settle();

        void AssertOffOnThePage(PhysicalKey key, RawInputModifiers modifiers, int before, int after)
        {
            Toggle(window);
            window.Press(key, modifiers);
            Assert.Equal(before, items.Count);

            Toggle(window);
            window.Press(key, modifiers);
            Assert.Equal(after, items.Count);
        }

        AssertOffOnThePage(PhysicalKey.Z, RawInputModifiers.Control, 2, 1);
        AssertOffOnThePage(PhysicalKey.Z, RawInputModifiers.Control | RawInputModifiers.Shift, 1, 2);
    }

    [AvaloniaFact]
    public void Press_EachKeyOfTheTree_ChangesNothingOnThePage()
    {
        var screen = TreeMainScreen.Show(windows);
        var layer = screen.LayerNode(1);
        screen.Tree.Selection.SelectedNode = layer;
        screen.Tree.Selection.CursorNode = layer;
        screen.Window.Settle();
        screen.View.Entries.EntryOf(layer)!.Focus(NavigationMethod.Tab);
        screen.Window.Settle();
        Assert.True(screen.View.IsKeyboardFocusWithin);

        string State() => string.Join("|", AllNodes(screen.Tree.Roots).Select(node => $"{node.Header} {node.IsExpanded}"))
                          + $"|{screen.Undo.StepCount}|{screen.Tree.Selection.SelectedNode?.Header}|{screen.Layer(1).Hidden.Value}";
        Toggle(screen.Window);
        var before = State();
        var focused = screen.Window.FocusManager!.GetFocusedElement();

        var shortcuts = screen.ViewModel.Shortcuts;
        var others = new[] { "File.New", "File.Open", "File.Save", "File.SaveAs", "Tree.ClearSearch" }.Select(name => shortcuts[name]).ToList();
        var gestures = screen.Window.KeyBindings.Select(binding => binding.Gesture).OfType<KeyGesture>().Except(others.OfType<KeyGesture>()).ToList();
        Assert.True(gestures.Count > 20);
        foreach (var gesture in gestures)
        {
            var modifiers = (RawInputModifiers)gesture.KeyModifiers;
            screen.Window.KeyPress(gesture.Key, modifiers, PhysicalKey.None, null);
            screen.Window.KeyRelease(gesture.Key, modifiers, PhysicalKey.None, null);
            screen.Window.Settle();

            Assert.True(screen.ViewModel.StartPage.IsOpen, $"{gesture} closed the page.");
            Assert.Equal(before, State());
            Assert.Same(focused, screen.Window.FocusManager!.GetFocusedElement());
        }

        Toggle(screen.Window);
        screen.View.Entries.EntryOf(layer)!.Focus(NavigationMethod.Tab);
        screen.Window.Settle();
        screen.Window.Press(PhysicalKey.Delete);
        Assert.NotEqual(before, State());
    }

    private static IEnumerable<TreeNode> AllNodes(IEnumerable<TreeNode> nodes) =>
        nodes.SelectMany(node => AllNodes(node.Children).Prepend(node));

    [AvaloniaFact]
    public void Press_CtrlSpace_MaximizesAnAreaOnlyAfterThePageCloses()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var areas = window.FindControl<PanelAreas>("panelAreas")!;
        window.Hover(TestServiceProviderFactory.PanelSideAt(window, PanelSidePosition.Right));
        Assert.NotNull(areas.AreaUnderPointer);

        Toggle(window);
        window.Press(PhysicalKey.Space, RawInputModifiers.Control);
        Assert.Null(areas.Tree!.Maximized);
        Assert.True(viewModel.StartPage.IsOpen);

        Toggle(window);
        window.Hover(TestServiceProviderFactory.PanelSideAt(window, PanelSidePosition.Right));
        window.Press(PhysicalKey.Space, RawInputModifiers.Control);
        Assert.Same(viewModel.Areas.Leaves()[(int)PanelSidePosition.Right], areas.Tree!.Maximized);
    }

    // The focus is on the first card, the one of the open project. A click closes the page.
    [AvaloniaFact]
    public void Press_Space_ClicksTheCardOnlyWithoutCtrl()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.ProjectFile.ProjectPath = temp.File("open.cmix", "");
        Toggle(window);
        Assert.IsType<CardProject>(window.FocusManager!.GetFocusedElement());

        foreach (var atRelease in new[] { RawInputModifiers.Control, RawInputModifiers.None })
        {
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.Control);
            window.KeyReleaseQwerty(PhysicalKey.Space, atRelease);
            window.Settle();
            Assert.True(viewModel.StartPage.IsOpen);
        }

        window.Press(PhysicalKey.Space);
        Assert.False(viewModel.StartPage.IsOpen);
    }

    [AvaloniaFact]
    public void Press_AltF_ClearsTheSearchAndKeepsTheFocusInThePage()
    {
        var screen = TreeMainScreen.Show(windows);
        Toggle(screen.Window);
        screen.Tree.Search.SearchText = "Layer";
        screen.Window.Settle();
        Assert.True(screen.Tree.Search.IsSearchActive);

        screen.Window.Press(PhysicalKey.F, RawInputModifiers.Alt);

        Assert.False(screen.Tree.Search.IsSearchActive);
        Assert.True(screen.ViewModel.StartPage.IsOpen);
        Assert.True(PageOf(screen.Window).IsKeyboardFocusWithin);
    }

    [AvaloniaFact]
    public void Press_EscapeInTheSearchOfThePage_EmptiesOnlyThePage()
    {
        var screen = ShowTwoSearches();

        screen.Window.Press(PhysicalKey.Escape);

        Assert.Equal("", screen.ViewModel.StartPage.Projects.Choice.SearchText);
        Assert.Equal("Layer", screen.Tree.Search.SearchText);
        Assert.True(screen.ViewModel.StartPage.IsOpen);

        screen.Window.Press(PhysicalKey.Escape);
        Assert.Equal("Layer", screen.Tree.Search.SearchText);
        Assert.True(screen.ViewModel.StartPage.IsOpen);
    }

    [AvaloniaFact]
    public void Press_AltFInTheSearchOfThePage_EmptiesOnlyTheTree()
    {
        var screen = ShowTwoSearches();

        screen.Window.Press(PhysicalKey.F, RawInputModifiers.Alt);

        Assert.Equal("open", screen.ViewModel.StartPage.Projects.Choice.SearchText);
        Assert.Equal("", screen.Tree.Search.SearchText);
        Assert.True(PageOf(screen.Window).IsKeyboardFocusWithin);
    }

    // The focus is in the field of the page.
    private TreeMainScreen ShowTwoSearches()
    {
        var screen = TreeMainScreen.Show(windows);
        screen.ViewModel.ProjectFile.ProjectPath = temp.File("open.cmix", "");
        Toggle(screen.Window);
        screen.Tree.Search.SearchText = "Layer";
        var field = PageOf(screen.Window).GetVisualDescendants().OfType<TextBoxSearch>().Single();
        field.FocusInput();
        screen.Window.KeyTextInput("open");
        screen.Window.Settle();
        Assert.Equal("open", screen.ViewModel.StartPage.Projects.Choice.SearchText);
        Assert.True(screen.Tree.Search.IsSearchActive);
        return screen;
    }

    [AvaloniaFact]
    public void Press_AKeyOfThePreview_RunsOnlyAfterThePageCloses()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        TestServiceProviderFactory.ShowChoice(viewModel, PanelChoice.Preview, PanelSidePosition.Right);
        window.Settle();
        var preview = TestServiceProviderFactory.PanelSideAt(window, PanelSidePosition.Right);
        window.Hover(preview);
        var guides = preview.PreviewArea!.Guides;
        var hidden = guides.IsHidden;

        Toggle(window);
        window.Press(PhysicalKey.Z, RawInputModifiers.Shift | RawInputModifiers.Alt);
        Assert.Equal(hidden, guides.IsHidden);

        Toggle(window);
        window.Hover(preview);
        window.Press(PhysicalKey.Z, RawInputModifiers.Shift | RawInputModifiers.Alt);
        Assert.Equal(!hidden, guides.IsHidden);
    }

    [AvaloniaFact]
    public void Press_Tab_GoesFromTheFirstCardToItsPinAndToTheSecond()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.ProjectFile.ProjectPath = temp.File("second.cmix", "");
        viewModel.ProjectFile.ProjectPath = temp.File("first.cmix", "");
        Toggle(window);
        string? Focused() => (window.FocusManager!.GetFocusedElement() as CardProject)?.DataContext is CMiX.Studio.Avalonia.Shell.Projects.ProjectCard card ? card.Name : null;
        Assert.Equal("first", Focused());

        window.Press(PhysicalKey.Tab);
        Assert.Equal("pinToggle", (window.FocusManager!.GetFocusedElement() as ToggleButton)?.Name);

        window.Press(PhysicalKey.Tab);
        Assert.Equal("second", Focused());
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Press_TabAfterAPressOnAnEmptyPart_GoesToAControlOfThePage(bool isOnThePicture)
    {
        var dialogs = new FakeFileDialogManager(null);
        var (_, window, viewModel) = windows.ShowMainWindow(services => services.AddSingleton<IDialogService>(_ => new DialogService(dialogs)));
        var compositions = viewModel.Project.CompositionManager;
        compositions.Edits.AddItem(typeof(Composition));
        viewModel.ProjectFile.ProjectPath = temp.File("second.cmix", "");
        viewModel.ProjectFile.ProjectPath = temp.File("first.cmix", "");
        viewModel.ProjectFile.ProjectPath = null;
        Toggle(window);
        var page = PageOf(window);
        var cards = page.GetVisualDescendants().OfType<CardProject>().ToList();
        Assert.True(cards[0].IsFocused);
        var picture = page.GetVisualDescendants().OfType<PanelStartPicture>().Single();
        var empty = isOnThePicture
            ? picture.TranslatePoint(new Point(picture.Bounds.Width - 20, 20), window)!.Value
            : cards[0].TranslatePoint(new Point(cards[0].Bounds.Width + 4, 20), window)!.Value;

        for (var round = 0; round < 2; round++)
        {
            window.Click(empty);
            Assert.DoesNotContain(page.GetVisualDescendants().OfType<Button>(), button => button.IsFocused);

            window.Press(PhysicalKey.Z, RawInputModifiers.Control);
            window.Press(PhysicalKey.Space, RawInputModifiers.Control);
            window.Press(PhysicalKey.S, RawInputModifiers.Control);
            Assert.Single(compositions.ManagerData.Items);
            Assert.Null(viewModel.Areas.Maximized);
            Assert.Equal(round + 1, dialogs.TimesShown);
            Assert.True(viewModel.StartPage.IsOpen);

            window.Press(PhysicalKey.Tab);
            Assert.Contains(page.GetVisualDescendants().OfType<Button>(), button => button.IsFocused);

            for (var i = 0; i < 10 && !cards[0].IsFocused; i++)
                window.Press(PhysicalKey.Tab);
            Assert.True(cards[0].IsFocused);
        }
    }
}
