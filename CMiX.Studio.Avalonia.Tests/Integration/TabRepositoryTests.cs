using System.Globalization;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Prefabs;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Integration;

// The repository tabs bind to the manager of the repository, not to the DataContext of the window.
public class TabRepositoryTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    [AvaloniaFact]
    public void Show_TheTexturesTab_PresentsItsManagerAndThePanelOfTheSelectedTexture()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        var tabControl = TestServiceProviderFactory.MainTabControl(window);
        var texturesTab = tabControl.Items.OfType<TabRepository>()
            .Single(tab => ReferenceEquals(tab.DataContext, viewModel.TextureManager));

        tabControl.SelectedItem = texturesTab;
        Dispatcher.UIThread.RunJobs();

        // Only the selected tab realizes its content, so this is the textures manager.
        var repositoryManager = Assert.Single(window.GetVisualDescendants().OfType<ListRepository>());
        Assert.Same(viewModel.TextureManager, repositoryManager.DataContext);
        Assert.Same(viewModel.ControlRepository.Textures, repositoryManager.ItemsSource);

        viewModel.TextureManager.AddItem(typeof(CheckerBoard));
        var texture = Assert.Single(viewModel.TextureManager.ManagerData.Items);
        viewModel.TextureManager.SelectedItem = texture;
        TestServiceProviderFactory.Pump();

        Assert.Contains(viewModel.ControlRepository.Textures, item => ReferenceEquals(item, texture));

        // The editing panel is a logical child of the tab, so its bindings evaluate once
        // against the manager at load, which is where the startup accessor transients the
        // binding integrity test counts come from. Selecting an item must scope it to that
        // item, which is what makes those first evaluations transient rather than broken.
        var editingPanel = Assert.Single(window.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Texture>());
        Assert.Same(texture, editingPanel.DataContext);
    }

    [AvaloniaFact]
    public void Show_AShaderSourceInTheTexturesTab_FindsItsListForThePresetSelector()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var tabControl = TestServiceProviderFactory.MainTabControl(window);
        tabControl.SelectedItem = tabControl.Items.OfType<TabRepository>()
            .Single(tab => ReferenceEquals(tab.DataContext, viewModel.TextureManager));
        Dispatcher.UIThread.RunJobs();
        viewModel.TextureManager.AddItem(typeof(BubbleNoise));
        viewModel.TextureManager.SelectedItem = Assert.Single(viewModel.TextureManager.ManagerData.Items);
        TestServiceProviderFactory.Pump();

        var editingPanel = Assert.Single(window.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Texture>());
        var selector = Assert.Single(editingPanel.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Presets.SelectorPreset>());

        Assert.True(selector.IsVisible);
        Assert.NotNull(selector.ShaderPreset);
    }

    [AvaloniaFact]
    public void TheDeleteButton_HasTheRemoveEverywhereCommandOfTheManager_AndTheSelectedTexture()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var tabControl = TestServiceProviderFactory.MainTabControl(window);
        tabControl.SelectedItem = tabControl.Items.OfType<TabRepository>()
            .Single(tab => ReferenceEquals(tab.DataContext, viewModel.TextureManager));
        Dispatcher.UIThread.RunJobs();
        viewModel.TextureManager.AddItem(typeof(CheckerBoard));
        var texture = Assert.Single(viewModel.TextureManager.ManagerData.Items);
        viewModel.TextureManager.SelectedItem = texture;
        TestServiceProviderFactory.Pump();

        var repositoryManager = Assert.Single(window.GetVisualDescendants().OfType<ListRepository>());
        var delete = repositoryManager.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "removeButton");

        var converter = (IValueConverter)Application.Current!.FindResource("PrefabManagerToListCommand")!;
        var removeEverywhere = converter.Convert(viewModel.TextureManager, typeof(ICommand), ListAction.RemoveEverywhere, CultureInfo.InvariantCulture);
        Assert.NotNull(removeEverywhere);
        Assert.Same(removeEverywhere, delete.Command);
        Assert.Same(texture, delete.CommandParameter);
    }
}
