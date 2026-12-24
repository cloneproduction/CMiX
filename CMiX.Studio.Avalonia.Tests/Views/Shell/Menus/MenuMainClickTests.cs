using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Menus;

// A top item of the main menu opens its menu on every click: also after a click outside the menu closed it (see OutsideClick).
public class MenuMainClickTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static void Click(Window window, Control control) =>
        ClickAt(window, control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value);

    private static Popup PopupOf(MenuItem item) =>
        item.GetVisualDescendants().OfType<Popup>().First(popup => popup.Name == "PART_Popup");

    private (Window Window, MenuItem File) Show()
    {
        var (window, _) = ShowWithViewModel();
        return (window, MenuMainEntries.TopItem(window, "File"));
    }

    private (Window Window, CMiX.Studio.Avalonia.Shell.Windows.Main ViewModel) ShowWithViewModel()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        TestServiceProviderFactory.Pump();
        return (window, viewModel);
    }

    // An entry of an open menu is in the popup, its own top level.
    private static void ClickEntry(MenuItem entry)
    {
        var popupRoot = TopLevel.GetTopLevel(entry)!;
        ClickAt(popupRoot, entry.TranslatePoint(new Point(entry.Bounds.Width / 2, entry.Bounds.Height / 2), popupRoot)!.Value);
    }

    private static void ClickAt(TopLevel topLevel, Point point)
    {
        topLevel.MouseMove(point);
        topLevel.MouseDown(point, MouseButton.Left);
        topLevel.MouseUp(point, MouseButton.Left);
        TestServiceProviderFactory.Pump();
    }

    [AvaloniaFact]
    public void Click_TheFileItemThreeTimes_OpensClosesAndOpensItsMenu()
    {
        var (window, file) = Show();

        Click(window, file);
        Assert.True(PopupOf(file).IsOpen, "first click");

        Click(window, file);
        Assert.False(PopupOf(file).IsOpen, "second click");

        Click(window, file);
        Assert.True(PopupOf(file).IsOpen, "third click");

        file.Close();
    }

    // A click outside the menu closes it (OutsideClick). The next click on the item must open it again, every time.
    [AvaloniaFact]
    public void Click_TheFileItemAfterAClickOutside_OpensItsMenuAgain()
    {
        var (window, file) = Show();
        var outside = new Point(window.Bounds.Width / 2, window.Bounds.Height - 20);

        for (var round = 1; round <= 3; round++)
        {
            Click(window, file);
            Assert.True(file.IsSubMenuOpen, "open, round " + round);
            Assert.True(PopupOf(file).IsOpen, "popup open, round " + round);

            ClickAt(window, outside);
            Assert.False(PopupOf(file).IsOpen, "closed, round " + round);
            Assert.False(file.IsSubMenuOpen, "item closed, round " + round);
        }
    }

    private static MenuItem OpenEditEntry(Window window, string header)
    {
        var edit = MenuMainEntries.TopItem(window, "Edit");
        Click(window, edit);
        return edit.Items.OfType<MenuItem>().Single(item => (string?)item.Header == header);
    }

    [AvaloniaFact]
    public void Click_PreferencesInTheEditMenu_OpensThePreferencesAndClosesTheMenu()
    {
        var (window, viewModel) = ShowWithViewModel();
        viewModel.MainMenu.Preferences.Page = PreferencesPage.Sync;
        var entry = OpenEditEntry(window, "Preferences");

        ClickEntry(entry);

        var preferences = TestWindows.PreferencesOf(window);
        Assert.NotNull(preferences);
        Assert.True(preferences.IsVisible);
        Assert.Same(viewModel.MainMenu.Preferences, preferences.DataContext);
        Assert.Equal(PreferencesPage.Sync, viewModel.MainMenu.Preferences.Page);
        Assert.False(PopupOf(MenuMainEntries.TopItem(window, "Edit")).IsOpen);
    }

    [AvaloniaFact]
    public void Click_AboutInTheEditMenu_OpensTheAboutAndClosesTheMenu()
    {
        var (window, _) = ShowWithViewModel();
        var edit = MenuMainEntries.TopItem(window, "Edit");
        Click(window, edit);
        var entry = edit.Items.OfType<MenuItem>().Single(item => (string?)item.Header == "About CMiX");

        ClickEntry(entry);

        var menu = window.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Shell.Menus.MenuMain>().Single();
        var about = Assert.IsType<Flyout>(FlyoutBase.GetAttachedFlyout(menu));
        Assert.True(about.IsOpen);
        Assert.IsType<CMiX.Studio.Avalonia.Views.Shell.Dialogs.DialogAbout>(about.Content);
        Assert.False(PopupOf(edit).IsOpen);
        about.Hide();
    }

    [AvaloniaFact]
    public void Click_LastSessionWithNoFile_LogsItAndClosesTheMenu()
    {
        var (window, viewModel) = ShowWithViewModel();
        var file = MenuMainEntries.TopItem(window, "File");
        Click(window, file);
        var recover = file.Items.OfType<MenuItem>().Single(item => (string?)item.Header == "Recover");
        ClickEntry(recover);
        Assert.True(PopupOf(recover).IsOpen);

        ClickEntry(recover.Items.OfType<MenuItem>().Single(item => (string?)item.Header == "Last Session"));

        Assert.Equal("No last session to recover", viewModel.Log.Latest?.Text);
        Assert.False(PopupOf(file).IsOpen);
    }

    [AvaloniaFact]
    public void Press_OnTheMainWindow_LeavesPreferencesOpenAndAboutStillOpens()
    {
        var (window, _) = ShowWithViewModel();
        ClickEntry(OpenEditEntry(window, "Preferences"));
        var preferences = TestWindows.PreferencesOf(window);
        Assert.NotNull(preferences);

        ClickAt(window, new Point(window.Bounds.Width / 2, window.Bounds.Height - 20));
        Assert.True(preferences.IsVisible);

        ClickEntry(OpenEditEntry(window, "About CMiX"));
        var menu = window.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Shell.Menus.MenuMain>().Single();
        var about = Assert.IsType<Flyout>(FlyoutBase.GetAttachedFlyout(menu));
        Assert.True(about.IsOpen);
        Assert.True(preferences.IsVisible);
        about.Hide();
    }
}
