using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Prefabs;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Popups.Frames;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Camera = CMiX.Core.Rendering.Cameras.Camera;
using Layer = CMiX.Core.Compositing.Layer;
using LightEntity = CMiX.Core.Rendering.Lights.LightEntity;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Menus;

// The context menu of an entry in the lists of the project: its entities, its textures, its cameras and its lights.
// An item of these lists can be in a layer and not in the list of the manager of the tab.
public class RepositoryEntryMenuTests : IDisposable
{
    public static IEnumerable<object[]> Kinds() =>
        new[] { typeof(Entity), typeof(Camera), typeof(LightEntity) }.Select(kind => new object[] { kind });

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private sealed class Scene
    {
        public Window Window { get; init; } = null!;
        public IServiceProvider Provider { get; init; } = null!;
        public Main ViewModel { get; init; } = null!;
        public Type Kind { get; init; } = null!;
        public PrefabManager Manager { get; init; } = null!;
        public ListBoxCMiX List { get; init; } = null!;
        public UndoManager Undo { get; init; } = null!;

        public List<EntryIcon> Entries => List.GetVisualDescendants().OfType<EntryIcon>().ToList();

        public EntryIcon EntryOf(IControl item) => Entries.Single(entry => ReferenceEquals(entry.DataContext, item));

        // Every item of the kind in the project, in a layer or in the list of the tab.
        public IEnumerable<IControl> ItemsOfTheProject => IsTexture(Kind) ? ViewModel.ControlRepository.Textures
            : Kind == typeof(Camera) ? ViewModel.ControlRepository.Cameras
            : Kind == typeof(LightEntity) ? ViewModel.ControlRepository.Lights
            : ViewModel.ControlRepository.Entities;
    }

    private static bool IsTexture(Type kind) => typeof(ITextureSource).IsAssignableFrom(kind);

    private static PrefabManager LayerListOf(Layer layer, Type kind) =>
        kind == typeof(Camera) ? layer.CameraManager
        : kind == typeof(LightEntity) ? layer.LightManager
        : layer.ModelEntityManager;

    private Scene Show(Type kind, int count = 3)
    {
        var (provider, window, viewModel) = windows.ShowMainWindow();
        var manager = IsTexture(kind) ? viewModel.TextureManager
            : kind == typeof(Camera) ? viewModel.CameraManager
            : kind == typeof(LightEntity) ? viewModel.LightManager
            : viewModel.EntityManager;
        var tabs = TestServiceProviderFactory.MainTabControl(window);
        tabs.SelectedItem = tabs.Items.OfType<TabRepository>().Single(tab => ReferenceEquals(tab.DataContext, manager));
        Dispatcher.UIThread.RunJobs();
        for (var i = 0; i < count; i++)
            manager.Edits.AddItem(kind);
        TestServiceProviderFactory.Pump();

        var undo = provider.GetRequiredService<UndoManager>();
        undo.Clear();
        return new Scene
        {
            Window = window,
            Provider = provider,
            ViewModel = viewModel,
            Kind = kind,
            Manager = manager,
            List = window.GetVisualDescendants().OfType<ListRepository>().Single().GetVisualDescendants().OfType<ListBoxCMiX>().First(),
            Undo = undo
        };
    }

    // An item that lives in a layer. It shows in the list of the project, but not in the list of the manager of the tab.
    private static IControl AddToALayer(Scene screen)
    {
        var layer = (Layer)screen.Provider.GetRequiredService<ControlFactory>().Create(typeof(Layer));
        var list = LayerListOf(layer, screen.Kind);
        list.Edits.AddItem(screen.Kind);
        TestServiceProviderFactory.Pump();
        screen.Undo.Clear();
        return list.ManagerData.Items.Single();
    }

    private static ContextMenu? MenuOf(Control entry) =>
        entry.GetSelfAndVisualAncestors().OfType<Control>().Select(control => control.ContextMenu).FirstOrDefault(menu => menu is not null);

    private static MenuItem Entry(Control entry, string header) =>
        MenuOf(entry)!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, header));

    // The right click of a user raises ContextRequested on the entry.
    private static void OpenMenu(Control entry)
    {
        entry.RaiseEvent(new ContextRequestedEventArgs { Source = entry });
        Dispatcher.UIThread.RunJobs();
    }

    private static void Click(Control entry, string header)
    {
        OpenMenu(entry);
        Entry(entry, header).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        TestServiceProviderFactory.Pump();
    }

    [AvaloniaTheory]
    [MemberData(nameof(Kinds))]
    public void Menu_OfAnItem_HasItsNameAsTitleAndListsTheRepositoryEntries(Type kind)
    {
        var screen = Show(kind, 1);
        var item = screen.Manager.ManagerData.Items.Single();
        var entry = screen.EntryOf(item);

        OpenMenu(entry);
        var headers = MenuOf(entry)!.Items.OfType<MenuItem>().Select(menuItem => menuItem.Header).ToList();

        Assert.Equal(((IPrefab)item).Name.Value, PopupTitle.GetText(MenuOf(entry)!));
        Assert.Equal(
            new object[] { "Duplicate", "Rename", "-", "Delete Everywhere", "-", "Area" },
            headers);
    }

    [AvaloniaFact]
    public void Menu_OfATextureOfTheTexturesTab_HasItsNameAsTitleAndListsTheRepositoryEntries()
    {
        var screen = Show(typeof(Gradient), 1);
        var item = screen.Manager.ManagerData.Items.Single();
        var entry = screen.EntryOf(item);

        OpenMenu(entry);
        var headers = MenuOf(entry)!.Items.OfType<MenuItem>().Select(menuItem => menuItem.Header).ToList();

        Assert.Equal(((IPrefab)item).Name.Value, PopupTitle.GetText(MenuOf(entry)!));
        Assert.Equal(
            new object[] { "Duplicate", "Rename", "-", "Delete Everywhere", "-", "Area" },
            headers);
    }

    [AvaloniaFact]
    public void Duplicate_OnATextureOfTheTexturesTab_PutsTheCopyRightAfterItAsOneUndoStep()
    {
        var screen = Show(typeof(Gradient));
        var items = screen.Manager.ManagerData.Items.ToList();

        Click(screen.EntryOf(items[0]), "Duplicate");

        Assert.Equal(4, screen.Manager.ManagerData.Items.Count);
        Assert.Same(items[0], screen.Manager.ManagerData.Items[0]);
        Assert.IsType<Gradient>(screen.Manager.ManagerData.Items[1]);
        Assert.NotEqual(items[0].ID, screen.Manager.ManagerData.Items[1].ID);
        Assert.Equal(4, screen.ItemsOfTheProject.Count());

        screen.Undo.Undo();

        Assert.Equal(items, screen.Manager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Rename_OnATextureOfTheTexturesTab_StartsTheEditModeOfTheNameBox()
    {
        var screen = Show(typeof(Gradient), 1);
        var entry = screen.Entries.Single();

        OpenMenu(entry);
        Assert.True(Entry(entry, "Rename").IsEffectivelyEnabled);
        Click(entry, "Rename");

        Assert.True(entry.GetVisualDescendants().OfType<TextBoxEditable>().Single().IsEditing);
    }

    [AvaloniaFact]
    public void RemoveEverywhere_OnATextureOfTheTexturesTab_TakesItOutOfTheProjectAsOneUndoStep()
    {
        var screen = Show(typeof(Gradient));
        var items = screen.Manager.ManagerData.Items.ToList();

        Click(screen.EntryOf(items[1]), "Delete Everywhere");

        Assert.Equal(new[] { items[0], items[2] }, screen.Manager.ManagerData.Items);
        Assert.DoesNotContain(items[1], screen.ItemsOfTheProject);

        screen.Undo.Undo();

        Assert.Equal(items, screen.Manager.ManagerData.Items);
    }

    [AvaloniaFact]
    public void Open_TheMenu_UsesTheSharedPopupTheme()
    {
        var screen = Show(typeof(Entity), 1);
        var entry = screen.Entries.Single();

        OpenMenu(entry);

        MenuLook.AssertHasTheCMiXLook(MenuOf(entry)!);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Kinds))]
    public void Duplicate_OnAnEntryOfAnItemThatLivesInALayer_MakesACopyInTheProjectAsOneUndoStep(Type kind)
    {
        var screen = Show(kind);
        var inALayer = AddToALayer(screen);
        var before = screen.ItemsOfTheProject.Count();

        Click(screen.EntryOf(inALayer), "Duplicate");

        Assert.Equal(before + 1, screen.ItemsOfTheProject.Count());
        var copy = screen.Manager.ManagerData.Items.Last();
        Assert.NotEqual(inALayer.ID, copy.ID);
        Assert.IsType(kind, copy);

        screen.Undo.Undo();

        Assert.Equal(before, screen.ItemsOfTheProject.Count());
    }

    [AvaloniaTheory]
    [MemberData(nameof(Kinds))]
    public void Duplicate_OnAnEntryOfTheListOfTheTab_PutsTheCopyRightAfterIt(Type kind)
    {
        var screen = Show(kind);
        var items = screen.Manager.ManagerData.Items.ToList();

        Click(screen.EntryOf(items[0]), "Duplicate");

        Assert.Equal(4, screen.Manager.ManagerData.Items.Count);
        Assert.Same(items[0], screen.Manager.ManagerData.Items[0]);
        Assert.Same(items[1], screen.Manager.ManagerData.Items[2]);
        Assert.NotEqual(items[0].ID, screen.Manager.ManagerData.Items[1].ID);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Kinds))]
    public void RemoveEverywhere_FromTheMenu_TakesTheItemOutOfEveryListAsOneUndoStep(Type kind)
    {
        var screen = Show(kind);
        var inALayer = AddToALayer(screen);
        screen.Manager.Edits.AddExistingItem(inALayer);
        TestServiceProviderFactory.Pump();
        screen.Undo.Clear();
        var layerList = screen.ViewModel.ControlRepository.GetCollectionManagers(inALayer);
        Assert.Equal(2, layerList.Count);

        Click(screen.EntryOf(inALayer), "Delete Everywhere");

        Assert.Empty(screen.ViewModel.ControlRepository.GetCollectionManagers(inALayer));
        Assert.DoesNotContain(inALayer, screen.ItemsOfTheProject);

        screen.Undo.Undo();

        Assert.Equal(2, screen.ViewModel.ControlRepository.GetCollectionManagers(inALayer).Count);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Kinds))]
    public void Rename_FromTheMenu_StartsTheEditModeOfTheNameBox(Type kind)
    {
        var screen = Show(kind, 1);
        var entry = screen.Entries.Single();

        Click(entry, "Rename");

        Assert.True(entry.GetVisualDescendants().OfType<TextBoxEditable>().Single().IsEditing);
    }

    // The list builds only the entries in view and uses an entry again for another item.

    private static void ScrollTo(Scene screen, IControl item)
    {
        var scroll = screen.List.GetVisualDescendants().OfType<ScrollViewer>().First();
        scroll.Offset = new Vector(0, screen.List.Items.IndexOf(item) * (scroll.Extent.Height / screen.List.ItemCount));
        TestServiceProviderFactory.Pump();
    }

    private static TextBoxEditable NameBoxOf(Scene screen, IControl item) =>
        screen.EntryOf(item).GetVisualDescendants().OfType<TextBoxEditable>().Single();

    private static string[] NamesOf(IEnumerable<IControl> items) => items.Cast<IPrefab>().Select(item => item.Name.Value).ToArray();

    [AvaloniaTheory]
    [MemberData(nameof(Kinds))]
    public void Menu_AfterAScroll_ActsOnTheItemOfTheEntry(Type kind)
    {
        var screen = Show(kind, 30);
        var items = screen.Manager.ManagerData.Items.ToList();

        foreach (var index in new[] { 20, 3 })
        {
            var item = items[index];
            ScrollTo(screen, item);
            Assert.True(screen.Entries.Count < 15);

            OpenMenu(screen.EntryOf(item));
            Assert.Equal(((IPrefab)item).Name.Value, PopupTitle.GetText(MenuOf(screen.EntryOf(item))!));
            Click(screen.EntryOf(item), "Duplicate");
            Assert.Equal(31, screen.Manager.ManagerData.Items.Count);
            Assert.Same(item, screen.Manager.ManagerData.Items[index]);
            screen.Undo.Undo();
            TestServiceProviderFactory.Pump();
            Assert.Equal(items, screen.Manager.ManagerData.Items);

            ScrollTo(screen, item);
            Click(screen.EntryOf(item), "Delete Everywhere");
            Assert.Equal(items.Where(other => other != item), screen.Manager.ManagerData.Items);
            screen.Undo.Undo();
            TestServiceProviderFactory.Pump();
            Assert.Equal(items, screen.Manager.ManagerData.Items);
        }
    }

    [AvaloniaFact]
    public void RemoveEverywhere_OfASelectedItemOutOfView_KeepsTheEntriesInViewRight()
    {
        var screen = Show(typeof(Entity), 30);

        for (var round = 0; round < 2; round++)
        {
            var items = screen.List.Items.Cast<IControl>().ToList();
            ScrollTo(screen, items[0]);
            screen.Manager.SelectedItem = items[20];
            TestServiceProviderFactory.Pump();
            screen.Manager.Edits.RemoveEverywhere(items[20]);
            TestServiceProviderFactory.Pump();

            Assert.Equal(29, screen.List.ItemCount);
            Assert.Equal(items.Take(5), items.Take(5).Select(item => screen.EntryOf(item).DataContext));
            ScrollTo(screen, items[19]);
            Assert.Same(items[21], screen.EntryOf(items[21]).DataContext);

            screen.Undo.Undo();
            TestServiceProviderFactory.Pump();
            Assert.Equal(30, screen.List.ItemCount);
            Assert.Contains(items[20], screen.List.Items);
        }
    }

    // The name goes only to the item of the edit, whatever takes its entry out of the view. The wheel ends the edit with the typed name.
    [AvaloniaTheory]
    [InlineData("wheel")]
    [InlineData("scroll")]
    [InlineData("remove")]
    [InlineData("move")]
    public void Rename_WhenTheEntryLeavesTheView_ChangesNoOtherItem(string cause)
    {
        var screen = Show(typeof(Entity), 30);
        var items = screen.Manager.ManagerData.Items.ToList();
        var names = NamesOf(items);

        foreach (var index in new[] { 2, 3 })
        {
            ScrollTo(screen, items[0]);
            screen.Manager.SelectedItem = items[index];
            Click(screen.EntryOf(items[index]), "Rename");
            Assert.True(NameBoxOf(screen, items[index]).IsEditing);
            screen.Window.KeyTextInput("typed");

            if (cause == "wheel")
            {
                for (var turn = 0; turn < 10; turn++)
                    screen.Window.MouseWheel(screen.Window.CenterOf(screen.List), new Vector(0, -1));
                Assert.Equal("typed", ((IPrefab)items[index]).Name.Value);
            }
            else if (cause == "scroll")
                ScrollTo(screen, items[25]);
            else if (cause == "remove")
                screen.Manager.Edits.RemoveEverywhere(items[index]);
            else
                screen.Manager.ManagerData.Items.Move(index, 29);
            TestServiceProviderFactory.Pump();

            screen.Window.KeyTextInput("more");
            screen.Window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            screen.Window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            TestServiceProviderFactory.Pump();

            Assert.DoesNotContain(screen.List.GetVisualDescendants().OfType<TextBoxEditable>(), box => box.IsEditing);
            Assert.Equal(names.Where((_, other) => other != index), NamesOf(items.Where((_, other) => other != index)));
            ((IPrefab)items[index]).Name.Value = names[index];
            while (!screen.Manager.ManagerData.Items.SequenceEqual(items) && screen.Undo.CanUndo)
                screen.Undo.Undo();
            if (cause == "move")
                screen.Manager.ManagerData.Items.Move(29, index);
            TestServiceProviderFactory.Pump();
            Assert.Equal(items, screen.Manager.ManagerData.Items);
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(Kinds))]
    public void RightClick_AnUnselectedEntry_SelectsItAndOpensTheMenuOnThePress(Type kind)
    {
        var screen = Show(kind);
        var items = screen.Manager.ManagerData.Items.ToList();
        Assert.Same(items[2], screen.Manager.SelectedItem);
        var entry = screen.EntryOf(items[0]);
        var point = screen.Window.CenterOf(entry);

        screen.Window.MouseMove(point);
        Dispatcher.UIThread.RunJobs();
        screen.Window.MouseDown(point, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();

        Assert.Same(items[0], screen.Manager.SelectedItem);
        Assert.True(MenuOf(entry)!.IsOpen);

        screen.Window.MouseUp(point, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();

        Assert.True(MenuOf(entry)!.IsOpen);
        Assert.False(entry.GetVisualDescendants().OfType<TextBoxEditable>().Single().IsEditing);
    }
}
