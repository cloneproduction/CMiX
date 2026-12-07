using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Presets;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Editing;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ViewBeatStepModulator = CMiX.Studio.Avalonia.Views.BeatStepModulator;

namespace CMiX.Studio.Avalonia.Tests
{
    // A binding of a command to a wrong name gives no build error and no exception. The control
    // just has no command. These tests show each view and check that its controls hold the commands of the manager.
    public class CommandBindingTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static PrefabManager LayerManagerWithItems(int count)
        {
            var provider = TestServiceProviderFactory.Create();
            var compositions = provider.GetRequiredService<PrefabManager>();
            compositions.AddItem(typeof(Composition));
            var layers = ((Composition)compositions.SelectedItem).LayerManager;
            for (var i = 0; i < count; i++)
                layers.AddItem(typeof(Layer));
            return layers;
        }

        private void Show(Control view)
        {
            windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
            Dispatcher.UIThread.RunJobs();
        }

        private static List<ICommand?> CommandsOf(Control view) =>
            view.GetVisualDescendants().OfType<ICommandSource>().Select(source => source.Command).ToList();

        [AvaloniaFact]
        public void MenuMain_AboutEntry_HoldsTheShowAboutCommand()
        {
            var menu = TestServiceProviderFactory.Create().GetRequiredService<MainMenu>();
            var view = new Views.Menus.MenuMain { DataContext = menu };
            Show(view);

            var about = EditEntry(view, "About CMiX");

            Assert.Same(menu.ShowAboutCommand, about.Command);
        }

        private static MenuItem EditEntry(Views.Menus.MenuMain view, string header)
        {
            var edit = view.GetVisualDescendants().OfType<Menu>().Single().Items.OfType<MenuItem>().Single(item => (string?)item.Header == "Edit");
            return edit.Items.OfType<MenuItem>().Single(item => (string?)item.Header == header);
        }

        [AvaloniaFact]
        public void MenuMain_PreferencesEntry_HoldsTheOpenCommandOfThePreferences()
        {
            var menu = TestServiceProviderFactory.Create().GetRequiredService<MainMenu>();
            var view = new Views.Menus.MenuMain { DataContext = menu };
            Show(view);

            var preferences = EditEntry(view, "Preferences");

            Assert.Same(menu.Preferences.OpenCommand, preferences.Command);
        }

        [AvaloniaFact]
        public void TheSelectorPrefab_MinusButton_HoldsTheCommandThatClearsTheSelection()
        {
            var manager = LayerManagerWithItems(2);
            var view = new Views.Lists.SelectorPrefab { DataContext = manager, ItemsSource = manager.ManagerData.Items };
            Show(view);

            var button = view.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "deleteItemButton");

            Assert.Same(manager.ClearSelectionCommand, button.Command);
        }

        [AvaloniaFact]
        public void Scan_TheComposableToolbar_HoldsTheAddMoveAndRemoveCommands()
        {
            var manager = LayerManagerWithItems(2);
            var view = new Views.Controls.Composable.ToolbarComposable { DataContext = manager };
            Show(view);
            var reorder = (ManagerReorder)manager.ManagerReorder;

            var commands = CommandsOf(view);

            Assert.Contains(manager.AddItemCommand, commands);
            Assert.Contains(reorder.MoveItemUpCommand, commands);
            Assert.Contains(reorder.MoveItemDownCommand, commands);
            Assert.Contains(manager.RemoveItemCommand, commands);
        }

        [AvaloniaFact]
        public void ToolbarProjectTree_ClearSoloButton_HoldsTheClearSoloCommand()
        {
            var tree = TreeFixtures.CreateScene().Tree;
            var view = new Views.Controls.Tree.ToolbarProjectTree { DataContext = tree };
            Show(view);

            var button = view.GetVisualDescendants().OfType<ToggleButton>().Single(b => b.Name == "clearSoloButton");

            Assert.Same(tree.ClearSoloCommand, button.Command);
        }

        [AvaloniaFact]
        public void ListCardComposable_AddButton_HoldsTheAddCommandWithTheItemType()
        {
            var manager = LayerManagerWithItems(1);
            var view = new Views.Controls.Composable.ListCardComposable { ItemType = typeof(Layer), DataContext = manager };
            Show(view);

            var button = view.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "addButton");

            Assert.Same(manager.AddItemCommand, button.Command);
            Assert.Equal(typeof(Layer), button.CommandParameter);
        }

        [AvaloniaFact]
        public void Scan_TheListPrefabSlot_HoldsTheMoveAndRemoveCommands()
        {
            var manager = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
            var view = new Views.Lists.ListPrefabSlot { DataContext = manager };
            Show(view);
            var reorder = (ManagerReorder)manager.ManagerReorder;

            var commands = CommandsOf(view);

            Assert.Contains(manager.RemoveItemCommand, commands);
            Assert.Contains(reorder.MoveItemUpCommand, commands);
            Assert.Contains(reorder.MoveItemDownCommand, commands);
        }

        [AvaloniaFact]
        public void Scan_EachEntryOfTheListCardModifier_ClosesWithTheRemoveCommandOfTheManager()
        {
            var blur = (Blur)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Blur));
            blur.ModulatorManager.AddItem(typeof(FFTModulator));
            blur.ModulatorManager.AddItem(typeof(FFTModulator));
            var view = new Views.Controls.Layer.ListCardModifier { DataContext = blur.ModulatorManager, Caption = "Add Modulator" };
            Show(view);

            var entries = view.GetVisualDescendants().OfType<Card>().ToList();

            Assert.Equal(2, entries.Count);
            Assert.All(entries, entry => Assert.Same(blur.ModulatorManager.RemoveItemCommand, entry.CloseCommand));
        }

        [AvaloniaFact]
        public void Scan_TheBeatStepList_HoldsTheRemoveAndMoveCommands()
        {
            var modulator = (BeatStepModulator)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(BeatStepModulator));
            var view = new ViewBeatStepModulator { DataContext = modulator };
            Show(view);
            var reorder = (ManagerReorder)modulator.StepManager.ManagerReorder;

            var list = view.GetVisualDescendants().OfType<ListBoxEditable>().Single();

            Assert.Same(modulator.StepManager.RemoveItemCommand, list.RemoveCommand);
            Assert.Same(reorder.MoveItemUpCommand, list.MoveUpCommand);
            Assert.Same(reorder.MoveItemDownCommand, list.MoveDownCommand);
        }

        [AvaloniaFact]
        public void Scan_TheBeatStepList_HoldsTheManagerReorder()
        {
            var modulator = (BeatStepModulator)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(BeatStepModulator));
            var view = new ViewBeatStepModulator { DataContext = modulator };
            Show(view);

            var list = view.GetVisualDescendants().OfType<ListBoxEditable>().Single();

            Assert.Same(modulator.StepManager.ManagerReorder, list.ReorderTarget);
        }

        [AvaloniaFact]
        public void Scan_TheRepositoryList_HoldsTheRemoveEverywhereCommand()
        {
            var manager = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
            var view = new Views.Lists.ListRepository { DataContext = manager, ItemsSource = manager.ManagerData.Items };
            Show(view);

            var list = view.GetVisualDescendants().OfType<ListBoxRepository>().Single();

            Assert.Same(manager.RemoveEverywhereCommand, list.DeleteCommand);
        }

        [AvaloniaFact]
        public void SettingsSyncConnection_ConnectButton_HoldsTheConnectCommand()
        {
            var viewModel = TestServiceProviderFactory.Create().GetRequiredService<SyncSetup>();
            var view = new Views.Settings.SettingsSyncConnection { DataContext = viewModel };
            Show(view);

            var button = view.FindControl<Button>("connectButton")!;

            Assert.Same(viewModel.ConnectCommand, button.Command);
        }

        [AvaloniaFact]
        public void SettingsSyncConnection_RevertButton_HoldsTheLoadConnectionCommand()
        {
            var viewModel = TestServiceProviderFactory.Create().GetRequiredService<SyncSetup>();
            var view = new Views.Settings.SettingsSyncConnection { DataContext = viewModel };
            Show(view);

            var button = view.FindControl<Button>("revertButton")!;

            Assert.Same(viewModel.LoadConnectionCommand, button.Command);
        }

        [AvaloniaFact]
        public void SettingsSync_ConnectionButton_HoldsTheOpenPageCommandOfPreferencesWithSync()
        {
            var main = TestServiceProviderFactory.Create().GetRequiredService<Main>();
            var view = new Views.Settings.SettingsSync { DataContext = main.SettingsSync };
            windows.Add(new Window { DataContext = main, Content = view, Width = 400, Height = 400 }).Show();
            Dispatcher.UIThread.RunJobs();

            var button = view.FindControl<Button>("connectionButton")!;

            Assert.Same(main.Preferences.OpenPageCommand, button.Command);
            Assert.Equal(PreferencesPage.Sync, button.CommandParameter);
        }

        [AvaloniaFact]
        public void SettingsSync_ResolveSyncEntries_HoldThePushAndPullCommands()
        {
            var viewModel = TestServiceProviderFactory.Create().GetRequiredService<SyncSetup>();
            var view = new Views.Settings.SettingsSync { DataContext = viewModel };
            Show(view);
            var syncButton = view.FindControl<Button>("syncButton")!;
            syncButton.Flyout!.ShowAt(syncButton);
            Dispatcher.UIThread.RunJobs();

            var entries = ((MenuFlyout)syncButton.Flyout).Items.OfType<MenuItem>().ToList();

            Assert.Equal(new ICommand?[] { viewModel.Peer.PushCommand, viewModel.Peer.PullCommand }, entries.Select(entry => entry.Command));
            syncButton.Flyout.Hide();
        }

        [AvaloniaFact]
        public void Show_TheWindowButtons_HoldTheWindowCommands()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            var buttons = window.GetVisualDescendants().OfType<Views.Windows.ToolbarWindow>().Single();
            var commands = viewModel.WindowCommands;

            Assert.Equal(
                new ICommand?[] { commands.CloseWindowCommand, commands.MaximizeWindowCommand, commands.MinimizeWindowCommand },
                CommandsOf(buttons));
        }

        [AvaloniaFact]
        public void SelectorPreset_PickOfAnEntry_RunsTheApplyPresetCommand()
        {
            var provider = TestServiceProviderFactory.Create();
            var compositions = provider.GetRequiredService<PrefabManager>();
            compositions.AddItem(typeof(Composition));
            var layers = ((Composition)compositions.SelectedItem).LayerManager;
            layers.AddItem(typeof(Layer));
            var filters = ((Layer)layers.SelectedItem).TextureModifierManager;
            filters.AddItem(typeof(Mosaic));
            var view = new Views.Controls.Layer.ListCardModifier { DataContext = filters, Caption = "Add", AddContent = new Button() };
            var window = windows.Add(new Window { Content = view, Width = 400, Height = 800 });
            Views.Windows.WindowContext.SetContext(window, provider.GetRequiredService<Views.Windows.WindowContext>());
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var selector = view.GetVisualDescendants().OfType<Views.Controls.Presets.SelectorPreset>().Single();
            Assert.Same(selector.Selection?.Groups, selector.List.Groups);
            var group = selector.List.Groups!.First();

            selector.List.Pick(group, group.Items.Single(item => item.Text == "Dots"));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("Dots", ((Mosaic)filters.ManagerData.Items[0]).PresetName);
        }

        [AvaloniaFact]
        public void SelectorPreset_SaveEntry_RunsTheSavePresetCommand()
        {
            using var presetsRoot = TempFolder.Create("presets");
            var provider = TestServiceProviderFactory.Create(services =>
                services.AddSingleton(provider => new PresetFiles(presetsRoot.Path, provider.GetRequiredService<FactoryPresets>())));
            var compositions = provider.GetRequiredService<PrefabManager>();
            compositions.AddItem(typeof(Composition));
            var layers = ((Composition)compositions.SelectedItem).LayerManager;
            layers.AddItem(typeof(Layer));
            var filters = ((Layer)layers.SelectedItem).TextureModifierManager;
            filters.AddItem(typeof(Mosaic));
            var view = new Views.Controls.Layer.ListCardModifier { DataContext = filters, Caption = "Add", AddContent = new Button() };
            var window = windows.Add(new Window { Content = view, Width = 400, Height = 800 });
            Views.Windows.WindowContext.SetContext(window, provider.GetRequiredService<Views.Windows.WindowContext>());
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var selector = view.GetVisualDescendants().OfType<Views.Controls.Presets.SelectorPreset>().Single();

            selector.Toggle.Open();
            Dispatcher.UIThread.RunJobs();
            PopupMouse.ClickEntry(selector.SaveEntry);
            var input = TopLevel.GetTopLevel(selector.SaveName)!;
            input.KeyTextInput("Mine");
            input.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("Mine", ((Mosaic)filters.ManagerData.Items[0]).PresetName);
        }

        [AvaloniaFact]
        public void SelectorPreset_MinusOfAUserEntry_RunsTheRemovePresetCommand()
        {
            using var presetsRoot = TempFolder.Create("presets");
            var provider = TestServiceProviderFactory.Create(services =>
                services.AddSingleton(provider => new PresetFiles(presetsRoot.Path, provider.GetRequiredService<FactoryPresets>())));
            var compositions = provider.GetRequiredService<PrefabManager>();
            compositions.AddItem(typeof(Composition));
            var layers = ((Composition)compositions.SelectedItem).LayerManager;
            layers.AddItem(typeof(Layer));
            var filters = ((Layer)layers.SelectedItem).TextureModifierManager;
            filters.AddItem(typeof(Mosaic));
            var view = new Views.Controls.Layer.ListCardModifier { DataContext = filters, Caption = "Add", AddContent = new Button() };
            var window = windows.Add(new Window { Content = view, Width = 400, Height = 800 });
            Views.Windows.WindowContext.SetContext(window, provider.GetRequiredService<Views.Windows.WindowContext>());
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var selector = view.GetVisualDescendants().OfType<Views.Controls.Presets.SelectorPreset>().Single();
            selector.Selection!.SavePresetCommand.Execute("Mine");
            selector.Toggle.Open();
            Dispatcher.UIThread.RunJobs();
            var mine = selector.Selection.CurrentPreset!;

            var minus = selector.List.EntryOf(selector.List.Groups!.Single().Items.Single(item => item.Text == "Mine"))!
                .GetVisualDescendants().OfType<CMiX.UI.Controls.Buttons.ButtonIcon>().Single();

            Assert.Same(selector.Selection.RemovePresetCommand, minus.Command);
            Assert.Same(mine, minus.CommandParameter);
        }
    }
}
