using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.DependencyInjection;
using CMiX.Core.Tests;
using CMiX.Core.Tests.Support;
using CMiX.Foundation.Networking.Credentials;
using CMiX.Foundation.Networking.Store;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.DependencyInjection;
using CMiX.Studio.Avalonia.Shell.Prompts;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The object graph of the Studio, then the fakes that replace the types of the app.
public static class TestServiceProviderFactory
{
    public static IServiceProvider Create() => Create(_ => { });

    // The registrations of the app, then the replacements of one test.
    public static IServiceProvider Create(Action<IServiceCollection> replace)
    {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddCMiXCore();
        var settingsPath = Path.Combine(Path.GetTempPath(), $"cmix-studiosettings-{Guid.NewGuid():N}", StudioSettings.FileName);
        // The defaults, with a file path in the temp folder. A test never reads or writes the file of the user.
        var shortcutsPath = Path.Combine(Path.GetTempPath(), $"cmix-shortcuts-{Guid.NewGuid():N}", ShortcutMap.FileName);
        // The copies of the project go here, never into the temp folder of the system. The close of the main window removes it.
        var tempFolder = TempFolder.PathOnly("studiotemp");
        serviceCollection.AddSingleton(tempFolder);
        // No shipped file exists there, so each test starts with the defaults.
        serviceCollection.AddCMiXStudio(settingsPath, tempFolder.PathOf(StudioSettings.FileName), shortcutsPath,
                                        tempFolder.PathOf(StartPageSettings.FileName), tempFolder.Path);
        serviceCollection.AddSingleton<FakeUnsavedChangesPrompt>();
        serviceCollection.AddSingleton<IUnsavedChangesPrompt>(provider => provider.GetRequiredService<FakeUnsavedChangesPrompt>());
        serviceCollection.AddSingleton<FakeRunningShowPrompt>();
        serviceCollection.AddSingleton<IRunningShowPrompt>(provider => provider.GetRequiredService<FakeRunningShowPrompt>());
        // The defaults, with no file. A test never reads or writes the settings file of the Studio.
        serviceCollection.AddSingleton(_ => new InterfaceState());
        serviceCollection.AddSingleton<ICredentialStore, FakeCredentialStore>();
        // A test never listens on the Redis channels of the user.
        serviceCollection.AddSingleton<FakeLatestMessages>();
        serviceCollection.AddSingleton<ILatestMessages>(provider => provider.GetRequiredService<FakeLatestMessages>());
        // A test never reads the image of the engine of the user.
        serviceCollection.AddSingleton<FakeOutputPicture>();
        serviceCollection.AddSingleton<IOutputPicture>(provider => provider.GetRequiredService<FakeOutputPicture>());
        // The shortcuts are not loaded, so no file is written.
        serviceCollection.AddSingleton(_ => new ShortcutMap(shortcutsPath));
        // A test does not depend on the keyboard of the computer.
        serviceCollection.AddSingleton<IKeyboardLanguage, FakeKeyboardLanguage>();
        replace(serviceCollection);

        return serviceCollection.BuildServiceProvider();
    }

    public static CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow CreateMainWindow(IServiceProvider provider)
    {
        var window = provider.GetRequiredService<StudioStartup>().CreateMainWindow();
        var tempFolder = provider.GetRequiredService<TempFolder>();
        window.Closed += (_, _) => tempFolder.Dispose();
        return window;
    }

    // The common starting point for a test that exercises the app through its real window:
    // build a provider, resolve and show MainWindow, and pump once so the initial layout and
    // binding pass settles before the test starts driving it.
    public static (IServiceProvider Provider, CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow Window, Main ViewModel) ShowMainWindow() =>
        ShowMainWindow(_ => { });

    public static (IServiceProvider Provider, CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow Window, Main ViewModel) ShowMainWindow(Action<IServiceCollection> replace)
    {
        var provider = Create(replace);
        var window = CreateMainWindow(provider);
        var settingsFile = provider.GetRequiredService<SettingsFile<StudioSettings>>();
        window.Closed += (_, _) => RemoveSettingsFolderOf(settingsFile);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (provider, window, provider.GetRequiredService<Main>());
    }

    // Removes the folder of the settings file and all that it holds.
    public static void RemoveSettingsFolderOf(SettingsFile<StudioSettings> file)
    {
        var folder = Path.GetDirectoryName(file.FilePath)!;
        if (Directory.Exists(folder))
            Directory.Delete(folder, true);
    }

    // New items start collapsed. A test that looks at the entries under a new item opens them first.
    public static void ExpandAll(CMiX.Studio.Avalonia.Tree.ProjectTree tree)
    {
        static void Open(CMiX.Studio.Avalonia.Tree.Nodes.TreeNode node)
        {
            node.IsExpanded = true;
            foreach (var child in node.Children)
                Open(child);
        }

        foreach (var root in tree.Roots)
            Open(root);
    }

    // Runs two dispatcher passes, so the bindings and the layout settle.
    public static void Pump()
    {
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
    }

    // The app has exactly one top level TabControl, the same one every test that drives the
    // real window through its tabs needs to find first.
    // The tabs of the main window. When no side shows them, the right side shows them from now on.
    public static TabControl MainTabControl(CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow window)
    {
        if (!window.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Shell.Areas.PanelMainTabs>().Any())
            ShowChoice(window, PanelChoice.Tabs, PanelSidePosition.Right);

        return window.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Shell.Areas.PanelMainTabs>().First()
            .GetVisualDescendants().OfType<TabControl>().First();
    }

    // Shows the tab of the main window whose icon has this key, as the user does with a click on its header.
    public static TabItem SelectMainTab(CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow window, string iconKey)
    {
        var tabs = MainTabControl(window);
        var tab = tabs.Items.OfType<TabItem>().Single(item => item.Header is CMiX.UI.Controls.Parts.AppIcon icon && icon.IconKey == iconKey);
        tabs.SelectedItem = tab;
        Pump();
        return tab;
    }

    // Makes this side of the main window show this choice, as the user does with a pick in the list of the side.
    public static void ShowChoice(CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow window, PanelChoice choice, PanelSidePosition position) =>
        ShowChoice((Main)window.DataContext!, choice, position);

    // The area of the side is the leaf at the index of the side, in reading order: Left is the second leaf, Right the third.
    public static void ShowChoice(Main viewModel, PanelChoice choice, PanelSidePosition position)
    {
        viewModel.Areas.Leaves()[(int)position].Key = choice.Key;
        Pump();
    }

    // What the area of the side shows.
    public static PanelChoice ChoiceAt(Main viewModel, PanelSidePosition position) =>
        PanelChoice.OfAreaKey(viewModel.Areas.Leaves()[(int)position].Key);

    // The PanelSide of the area of the side.
    public static CMiX.Studio.Avalonia.Views.Shell.Areas.PanelSide PanelSideAt(CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow window, PanelSidePosition position)
    {
        var viewModel = (Main)window.DataContext!;
        var areas = window.FindControl<CMiX.UI.Areas.PanelAreas>("panelAreas")!;
        return (CMiX.Studio.Avalonia.Views.Shell.Areas.PanelSide)areas.HostOf(viewModel.Areas.Leaves()[(int)position])!.Child!;
    }

    // The side panels of the window from left to right. The Tempo area is not a side panel.
    public static List<CMiX.Studio.Avalonia.Views.Shell.Areas.PanelSide> SidePanelsFromLeftToRight(Visual window) =>
        window.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Shell.Areas.PanelSide>()
            .Where(side => side.Choice != PanelChoice.Tempo)
            .OrderBy(side => side.TranslatePoint(default, window)!.Value.X).ToList();
}
