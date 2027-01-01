using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Entities;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Prefabs;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Integration;

// The flow in the real window: pick a texture in the swap list with the keyboard, then undo and redo with the keys of the window.
public class SwapListUndoTests : IDisposable
{
    private sealed record Scene(CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow Window, PrefabManager Manager, IControl Texture, ListPrefabSlot Slot, UndoManager Undo);

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    // The texture "Torus" is in the repository. The Entities tab shows the texture slot of the selected entity.
    private Scene Show()
    {
        var (provider, window, viewModel) = windows.ShowMainWindow();

        viewModel.TextureManager.Edits.AddItem(typeof(CheckerBoard));
        var texture = viewModel.TextureManager.SelectedItem;
        ((IPrefab)texture).Name.Value = "Torus";

        viewModel.EntityManager.Edits.AddItem(typeof(Entity));
        var entity = (Entity)viewModel.EntityManager.SelectedItem;
        var manager = entity.Texture.DiffuseTexture.TextureManager;

        TestServiceProviderFactory.SelectMainTab(window, "Geometry");

        var slot = window.GetVisualDescendants().OfType<ListPrefabSlot>()
            .First(list => ReferenceEquals(list.ItemsSource, viewModel.ControlRepository.Textures)
                           && ReferenceEquals(list.DataContext, manager));

        return new Scene(window, manager, texture, slot, provider.GetRequiredService<UndoManager>());
    }

    private static void PickWithSearch(Scene setup, string text)
    {
        setup.Slot.FindControl<ToggleButton>("swapToggle")!.IsChecked = true;
        TestServiceProviderFactory.Pump();

        setup.Window.KeyTextInput(text);
        Dispatcher.UIThread.RunJobs();
        setup.Window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        TestServiceProviderFactory.Pump();
    }

    private static void Press(Scene setup, PhysicalKey key)
    {
        setup.Window.KeyPressQwerty(key, RawInputModifiers.Control);
        TestServiceProviderFactory.Pump();
    }

    [AvaloniaFact]
    public void Undo_AfterSearchEnterAndRemove_BringsTheTextureBack()
    {
        var setup = Show();
        var manager = setup.Manager;
        PickWithSearch(setup, "tor");

        manager.Edits.RemoveItem(manager.SelectedItem);
        TestServiceProviderFactory.Pump();
        Assert.DoesNotContain(setup.Texture, manager.ManagerData.Items);

        Press(setup, PhysicalKey.Z);

        Assert.Contains(setup.Texture, manager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Redo_AfterSearchEnterAndUndo_PutsTheTextureBack()
    {
        var setup = Show();
        var items = setup.Manager.ManagerData.Items;
        PickWithSearch(setup, "tor");
        Assert.Contains(setup.Texture, items);

        Press(setup, PhysicalKey.Z);
        Assert.DoesNotContain(setup.Texture, items);

        Press(setup, PhysicalKey.Y);

        Assert.Contains(setup.Texture, items);
    }
}
