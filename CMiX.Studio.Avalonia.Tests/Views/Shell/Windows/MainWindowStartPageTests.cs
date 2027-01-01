// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.Studio.Avalonia.Views.Shell.Projects;
using CMiX.Studio.Avalonia.Views.Shell.Windows;
using CMiX.UI.Areas;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Panels;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Windows;

// The start page in the main window: the home button, the focus, and the areas behind the page.
public class MainWindowStartPageTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly TempFolder temp = TempFolder.Create("mainwindowstartpage");

    public void Dispose()
    {
        windows.Dispose();
        temp.Dispose();
    }

    private static PanelStartPage? PageOf(Window window) => window.GetVisualDescendants().OfType<PanelStartPage>().SingleOrDefault();
    private static PanelAreas AreasOf(Window window) => window.FindControl<PanelAreas>("panelAreas")!;
    private static ToggleButton HomeOf(Window window) => window.FindControl<ToggleButton>("homeButton")!;
    private static IInputElement? FocusedIn(Window window) => window.FocusManager!.GetFocusedElement();

    private static List<Rect> PanelBoundsOf(Window window) =>
        AreasOf(window).GetVisualDescendants().OfType<PanelSide>()
            .Select(panel => new Rect(panel.Bounds.Size).TransformToAABB(panel.TransformToVisual(window)!.Value)).ToList();

    // The last path is the newest project, so its card is the first one.
    private static void AddRecent(Main viewModel, params string[] paths)
    {
        foreach (var path in paths)
            viewModel.ProjectFile.ProjectPath = path;
        viewModel.ProjectFile.ProjectPath = null;
    }

    private static async Task UntilReadAsync(Window window, StartPage page)
    {
        for (var i = 0; i < 1000 && !page.Projects.Cards.All(card => card.IsMissing || card.SavedAt is not null); i++)
            await Task.Delay(10);
        Assert.All(page.Projects.Cards, card => Assert.True(card.IsMissing || card.SavedAt is not null));
        window.Settle();
    }

    [AvaloniaFact]
    public void Show_TheWindow_BuildsThePageOnlyAtItsFirstShow()
    {
        var (_, window, _) = windows.ShowMainWindow();
        window.Settle();
        Assert.Null(PageOf(window));
        Assert.True(AreasOf(window).IsEffectivelyVisible);

        window.Click(HomeOf(window));
        var page = PageOf(window);
        Assert.True(page!.IsEffectivelyVisible);
        Assert.False(AreasOf(window).IsEffectivelyVisible);
        Assert.True(window.FindControl<Border>("titleBar")!.IsEffectivelyVisible);
        Assert.True(window.GetVisualDescendants().OfType<PanelFooter>().Single().IsEffectivelyVisible);

        window.Click(HomeOf(window));
        Assert.False(page.IsEffectivelyVisible);
        Assert.True(AreasOf(window).IsEffectivelyVisible);

        window.Click(HomeOf(window));
        Assert.Same(page, PageOf(window));
        Assert.True(page.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Click_TheHomeButtonTwoTimes_ShowsTheSameProjectAndTheSameAreas()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        window.Settle();
        var composition = viewModel.Project.CompositionManager.ManagerData.Items.Single();
        var replaced = 0;
        viewModel.ProjectFile.Replaced += () => replaced++;
        var panels = AreasOf(window).GetVisualDescendants().OfType<PanelSide>().ToList();
        var bounds = PanelBoundsOf(window);
        var leaves = viewModel.Areas.Leaves().ToList();

        window.Click(HomeOf(window));
        window.Click(HomeOf(window));

        Assert.Equal(0, replaced);
        Assert.Same(composition, viewModel.Project.CompositionManager.ManagerData.Items.Single());
        Assert.Equal(leaves, viewModel.Areas.Leaves());
        Assert.Equal(panels, AreasOf(window).GetVisualDescendants().OfType<PanelSide>());
        Assert.Equal(bounds, PanelBoundsOf(window));
    }

    [AvaloniaFact]
    public void Resize_WhileThePageShows_GivesTheAreasTheBoundsOfAWindowOfThatSize()
    {
        var (_, other, _) = windows.ShowMainWindow();
        other.Settle();
        var before = PanelBoundsOf(other);
        (other.Width, other.Height) = (1300, 700);
        other.Settle();
        var expected = PanelBoundsOf(other);
        Assert.NotEqual(before, expected);

        var (_, window, _) = windows.ShowMainWindow();
        window.Settle();
        Assert.Equal(before, PanelBoundsOf(window));
        var (width, height) = (window.Width, window.Height);

        window.Click(HomeOf(window));
        (window.Width, window.Height) = (1300, 700);
        window.Settle();
        window.Click(HomeOf(window));
        Assert.Equal(expected, PanelBoundsOf(window));

        window.Click(HomeOf(window));
        (window.Width, window.Height) = (width, height);
        window.Settle();
        window.Click(HomeOf(window));
        Assert.Equal(before, PanelBoundsOf(window));
    }

    [AvaloniaFact]
    public void HomeButton_WhileThePageIsOpen_IsOn()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var home = HomeOf(window);
        object? Fill() => home.GetVisualDescendants().OfType<BorderPositioned>().Single(border => border.Name == "border").Background;
        object? Token(string key) => Application.Current!.FindResource(key);

        Assert.Same(viewModel.StartPage.ToggleCommand, home.Command);
        Assert.Equal("Home", ((AppIcon)home.Content!).IconKey);
        Assert.True(home.TranslatePoint(default, window)!.Value.X < window.GetVisualDescendants().OfType<MenuMain>().Single().TranslatePoint(default, window)!.Value.X);

        foreach (var isOpen in new[] { true, false, true, false })
        {
            window.Click(home);
            window.Hover(new Point(window.Width / 2, window.Height / 2));

            Assert.Equal(isOpen, viewModel.StartPage.IsOpen);
            Assert.Equal(isOpen, home.IsChecked);
            Assert.Same(Token(isOpen ? "SurfaceOnBrush" : "SurfaceRaisedBrush"), Fill());
        }

        // The page closes with no click on the button.
        window.Click(home);
        viewModel.StartPage.ToggleCommand.Execute(null);
        window.Settle();
        Assert.False(home.IsChecked);
    }

    [AvaloniaFact]
    public void HomeButton_ItsTooltip_SaysWhatAClickDoesInEachLanguage()
    {
        var (provider, window, _) = windows.ShowMainWindow();
        var home = HomeOf(window);
        var language = provider.GetRequiredService<InterfaceState>();

        LanguageScope.ChangeTwoTimes(language, () => Assert.Equal("起始页", ToolTip.GetTip(home)), () => Assert.Equal("Start Page", ToolTip.GetTip(home)));
        window.Click(home);
        LanguageScope.ChangeTwoTimes(language, () => Assert.Equal("返回项目", ToolTip.GetTip(home)), () => Assert.Equal("Back to the Project", ToolTip.GetTip(home)));
        window.Click(home);
        Assert.Equal("Start Page", ToolTip.GetTip(home));
    }

    [AvaloniaFact]
    public void DoubleClick_TheHomeButton_KeepsTheWindowState()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        window.DoubleClick(window.CenterOf(HomeOf(window)));

        Assert.Equal(WindowState.Normal, window.WindowState);
        Assert.False(viewModel.StartPage.IsOpen);
    }

    [AvaloniaFact]
    public async Task Open_WithCards_FocusesTheFirstCardThatIsNotMissing()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        AddRecent(viewModel, temp.File("second.cmix", ""), temp.File("first.cmix", ""), temp.PathOf("gone.cmix"));

        // The first open comes before the read of the files, the second one after it.
        for (var round = 0; round < 2; round++)
        {
            window.Click(HomeOf(window));
            await UntilReadAsync(window, viewModel.StartPage);

            Assert.True(viewModel.StartPage.Projects.Cards[0].IsMissing);
            var focused = Assert.IsType<CardProject>(FocusedIn(window));
            Assert.Same(viewModel.StartPage.Projects.Cards[1], focused.DataContext);
            Assert.Same(focused.DataContext, viewModel.StartPage.Card);
            viewModel.StartPage.PointedCard = viewModel.StartPage.Projects.Cards[2];
            window.Click(HomeOf(window));
        }
    }

    [AvaloniaFact]
    public void Open_WithNoCard_FocusesTheButtonNew()
    {
        var (_, window, _) = windows.ShowMainWindow();

        for (var round = 0; round < 2; round++)
        {
            window.Click(HomeOf(window));
            Assert.Equal("newButton", Assert.IsType<Button>(FocusedIn(window)).Name);
            window.Click(HomeOf(window));
        }
    }

    [AvaloniaFact]
    public void Close_WithTheFocusInThePage_LeavesNoFocusInAHiddenControl()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        for (var round = 0; round < 2; round++)
        {
            viewModel.StartPage.ToggleCommand.Execute(null);
            window.Settle();
            Assert.True(PageOf(window)!.IsKeyboardFocusWithin);

            viewModel.StartPage.ToggleCommand.Execute(null);
            window.Settle();
            Assert.False(PageOf(window)!.IsKeyboardFocusWithin);
            Assert.True(FocusedIn(window) is null or Visual { IsEffectivelyVisible: true });
        }
    }
}
