using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tempo;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation.BaseControls;
using CMiX.Studio.Avalonia.Prefabs;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Controls.Vectors;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// In a view with x:CompileBindings="False", a binding of a command to a wrong name gives no build error and no exception.
// The control just has no command. These tests show each view and check that its controls hold the commands of the manager.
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
    public void FlipModifier_ResetOfAnAxis_RestoresOnlyThisAxis()
    {
        var modifier = (FlipModifier)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(FlipModifier));

        AssertEachAxisResetsAlone(new CMiX.Studio.Avalonia.Views.FlipModifier { DataContext = modifier }, modifier.DirectionXYZ);
    }

    [AvaloniaFact]
    public void TransformSRTModifier_ResetOfAnAxis_RestoresOnlyThisAxis()
    {
        var modifier = (TransformSRTModifier)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(TransformSRTModifier));

        AssertEachAxisResetsAlone(new CMiX.Studio.Avalonia.Views.TransformSRTModifier { DataContext = modifier }, modifier.DirectionXYZ);
    }

    private void AssertEachAxisResetsAlone(Control view, DirectionXYZ direction)
    {
        Show(view);
        var toggles = view.GetVisualDescendants().OfType<SelectorAxis3>().Single().GetVisualDescendants().OfType<ToggleButton>().ToList();
        GenericValue<bool>[] axes = [direction.DirectionX, direction.DirectionY, direction.DirectionZ];
        Assert.Equal(axes.Length, toggles.Count);

        for (var axis = 0; axis < axes.Length; axis++)
        {
            for (var time = 0; time < 2; time++)
            {
                foreach (var value in axes)
                    value.Value = !value.OriginalValue;

                MenuEntries.Click(MenuEntries.ById(ContextMenuRequest.Open(toggles[axis])!.Items, "value.reset"));

                Assert.All(axes, (value, index) => Assert.Equal(index == axis, value.Value == value.OriginalValue));
            }
        }
    }

    [AvaloniaFact]
    public void MenuMain_AboutEntry_HoldsTheShowAboutCommand()
    {
        var menu = TestServiceProviderFactory.Create().GetRequiredService<MainMenu>();
        var view = new CMiX.Studio.Avalonia.Views.Shell.Menus.MenuMain { DataContext = menu };
        Show(view);

        var about = EditEntry(view, "About CMiX");

        Assert.Same(menu.ShowAboutCommand, about.Command);
    }

    private static MenuItem EditEntry(CMiX.Studio.Avalonia.Views.Shell.Menus.MenuMain view, string header)
    {
        var edit = view.GetVisualDescendants().OfType<Menu>().Single().Items.OfType<MenuItem>().Single(item => (string?)item.Header == "Edit");
        return edit.Items.OfType<MenuItem>().Single(item => (string?)item.Header == header);
    }

    [AvaloniaFact]
    public void MenuMain_PreferencesEntry_HoldsTheOpenCommandOfThePreferences()
    {
        var menu = TestServiceProviderFactory.Create().GetRequiredService<MainMenu>();
        var view = new CMiX.Studio.Avalonia.Views.Shell.Menus.MenuMain { DataContext = menu };
        Show(view);

        var preferences = EditEntry(view, "Preferences");

        Assert.Same(menu.Preferences.OpenCommand, preferences.Command);
    }

    [AvaloniaFact]
    public void MainWindow_TheGroupKey_HoldsTheGroupItemsByKeyCommand()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        var binding = window.KeyBindings.Single(candidate => Equals(candidate.Gesture, viewModel.Shortcuts["Tree.Group"]));

        Assert.Same(viewModel.ProjectTree.ItemCommands.GroupItemsByKeyCommand, binding.Command);
    }

    [AvaloniaFact]
    public void MenuMain_RecoverEntries_HoldTheRecoverCommandsOfTheProjectFile()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        var entries = MenuMainEntries.OpenSubmenu(window, "File", "Recover");

        Assert.Equal(
            new ICommand?[] { viewModel.ProjectFile.RecoverLastSessionCommand, viewModel.ProjectFile.RecoverAutoSaveCommand },
            entries.Select(entry => entry.Command));
    }

    [AvaloniaFact]
    public void SelectorPrefab_MinusButton_HoldsTheCommandThatClearsTheSelection()
    {
        var manager = LayerManagerWithItems(2);
        var view = new CMiX.Studio.Avalonia.Views.Prefabs.SelectorPrefab { DataContext = manager, ItemsSource = manager.ManagerData.Items };
        Show(view);

        var button = view.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "deleteItemButton");

        Assert.Same(ViewListCommands.Of(manager, ListAction.ClearSelection), button.Command);
    }

    [AvaloniaFact]
    public void Scan_TheListPrefabSlot_HoldsTheMoveAndRemoveCommands()
    {
        var manager = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
        var view = new CMiX.Studio.Avalonia.Views.Prefabs.ListPrefabSlot { DataContext = manager };
        Show(view);

        var commands = CommandsOf(view);

        Assert.Contains(ViewListCommands.Of(manager, ListAction.RemoveItem), commands);
        Assert.Contains(ViewListCommands.Of(manager, ListAction.MoveItemUp), commands);
        Assert.Contains(ViewListCommands.Of(manager, ListAction.MoveItemDown), commands);
    }

    [AvaloniaFact]
    public void ListPrefabSlot_DuplicateButton_HoldsTheDuplicateItemCommand()
    {
        var manager = LayerManagerWithItems(1);
        var view = new CMiX.Studio.Avalonia.Views.Prefabs.ListPrefabSlot { DataContext = manager };
        Show(view);

        var button = view.FindControl<Button>("duplicateButton")!;

        Assert.Same(ViewListCommands.Of(manager, ListAction.DuplicateItem), button.Command);
    }

    [AvaloniaFact]
    public void ListPrefabSlot_ExistingItemsInThePopup_HoldTheAddExistingItemCommand()
    {
        var manager = LayerManagerWithItems(1);
        var view = new CMiX.Studio.Avalonia.Views.Prefabs.ListPrefabSlot { DataContext = manager, ItemsSource = manager.ManagerData.Items };
        Show(view);
        view.FindControl<ToggleButton>("swapToggle")!.IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        var existingItems = view.FindControl<ListPickerSearch>("existingItems")!;

        Assert.Same(manager, existingItems.DataContext);
        Assert.Same(ViewListCommands.Of(manager, ListAction.AddExistingItem), existingItems.ItemCommand);
    }

    [AvaloniaFact]
    public void Scan_EachEntryOfTheListCardModifier_ClosesWithTheRemoveCommandOfTheManager()
    {
        var blur = (Blur)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.AddItem(typeof(FFTModulator));
        blur.ModulatorManager.AddItem(typeof(FFTModulator));
        var view = new CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier { DataContext = blur.ModulatorManager, Caption = "Add Modulator" };
        Show(view);

        var entries = view.GetVisualDescendants().OfType<Card>().ToList();

        Assert.Equal(2, entries.Count);
        Assert.All(entries, entry => Assert.Same(ViewListCommands.Of(blur.ModulatorManager, ListAction.RemoveItem), entry.CloseCommand));
    }

    [AvaloniaFact]
    public void PanelMainTabs_NewEntityButton_HoldsTheAddItemCommand()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        TestServiceProviderFactory.SelectMainTab(window, "Geometry");

        Assert.Same(ViewListCommands.Of(viewModel.EntityManager, ListAction.AddItem), AddButtonOf(window, typeof(CMiX.Core.Entities.Entity)).Command);
    }

    [AvaloniaFact]
    public void PanelMainTabs_NewCameraButton_HoldsTheAddItemCommand()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        TestServiceProviderFactory.SelectMainTab(window, "Camera");

        Assert.Same(ViewListCommands.Of(viewModel.CameraManager, ListAction.AddItem), AddButtonOf(window, typeof(CMiX.Core.Rendering.Cameras.Camera)).Command);
    }

    [AvaloniaFact]
    public void PanelMainTabs_NewLightButton_HoldsTheAddItemCommand()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        TestServiceProviderFactory.SelectMainTab(window, "MeshLight");

        Assert.Same(ViewListCommands.Of(viewModel.LightManager, ListAction.AddItem), AddButtonOf(window, typeof(CMiX.Core.Rendering.Lights.LightEntity)).Command);
    }

    [AvaloniaFact]
    public void ColorPaletteModifier_NewColorButton_HoldsTheAddItemCommand()
    {
        var modifier = (ColorPaletteModifier)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(ColorPaletteModifier));
        var view = new CMiX.Studio.Avalonia.Views.ColorPaletteModifier { DataContext = modifier };
        Show(view);

        var button = AddButtonOf(view, typeof(CMiX.Core.Colors.Color));

        Assert.Same(ViewListCommands.Of(modifier.ColorManager, ListAction.AddItem), button.Command);
    }

    private static Button AddButtonOf(Control view, Type type) =>
        view.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.CommandParameter, type));

    [AvaloniaFact]
    public void Scan_TheRepositoryList_HoldsTheRemoveEverywhereCommand()
    {
        var manager = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
        var view = new CMiX.Studio.Avalonia.Views.Prefabs.ListRepository { DataContext = manager, ItemsSource = manager.ManagerData.Items };
        Show(view);

        var list = view.GetVisualDescendants().OfType<ListBoxRepository>().Single();

        Assert.Same(ViewListCommands.Of(manager, ListAction.RemoveEverywhere), list.RemoveCommand);
    }

    [AvaloniaFact]
    public void SettingsSyncConnection_ConnectButton_HoldsTheConnectCommand()
    {
        var viewModel = TestServiceProviderFactory.Create().GetRequiredService<SyncSetup>();
        var view = new CMiX.Studio.Avalonia.Views.Shell.Networking.SettingsSyncConnection { DataContext = viewModel };
        Show(view);

        var button = view.FindControl<Button>("connectButton")!;

        Assert.Same(viewModel.ConnectCommand, button.Command);
    }

    [AvaloniaFact]
    public void ColorCurves_ResetAllButton_HoldsTheResetAllCommand()
    {
        var filter = (ColorCurves)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(ColorCurves));
        var view = new CMiX.Studio.Avalonia.Views.ColorCurves { DataContext = filter };
        Show(view);

        var button = view.FindControl<Button>("resetAllButton")!;

        Assert.Same(filter.ResetAllCommand, button.Command);
    }

    [AvaloniaFact]
    public void EditorCurveValue_RemoveButton_HoldsTheRemoveSelectionCommandOfTheSync()
    {
        var filter = (ColorCurves)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(ColorCurves));
        var view = new CMiX.Studio.Avalonia.Views.ColorCurves { DataContext = filter };
        Show(view);

        var editor = view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Curves.EditorCurveValue>().Single();
        var sync = Assert.IsType<CMiX.Studio.Avalonia.Shell.Editing.CurveEditSync>(editor.GetVisualDescendants().OfType<CMiX.UI.Controls.Curves.EditorCurve>().Single().DataContext);
        var button = editor.FindControl<Button>("removeButton")!;

        Assert.Same(sync.RemoveSelectionCommand, button.Command);
    }

    [AvaloniaFact]
    public void EditorStepsValue_EditorAndStepsField_HoldTheResetCommandsOfTheirValues()
    {
        var blur = (Blur)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.AddItem(typeof(StepModulator));
        var modulator = (StepModulator)blur.ModulatorManager.SelectedItem;
        var view = new CMiX.Studio.Avalonia.Views.Modulation.EditorStepsValue { Value = modulator.Steps, Count = modulator.StepCount };
        Show(view);

        var editor = view.GetVisualDescendants().OfType<CMiX.UI.Controls.Steps.EditorSteps>().Single();
        var steps = view.FindControl<CMiX.UI.Controls.Number.DragValue>("dragValueCount")!;

        Assert.Same(modulator.Steps.ResetCommand, editor.ResetCommand);
        Assert.Same(modulator.StepCount.ResetCommand, steps.ResetCommand);
    }

    [AvaloniaFact]
    public void PanelBeat_BpmRow_HoldsTheResetCommandOfTheBeatIndex()
    {
        var blur = (Blur)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.AddItem(typeof(LFOModulator));
        var modulator = (LFOModulator)blur.ModulatorManager.SelectedItem;
        var view = new CMiX.Studio.Avalonia.Views.Modulation.PanelBeat { DataContext = modulator };
        Show(view);

        var row = view.GetVisualDescendants().OfType<CMiX.UI.Controls.Parts.ContentCaptioned>().Single();

        Assert.Same(modulator.BeatIndex.ResetCommand, row.ResetCommand);
    }

    [AvaloniaFact]
    public void PanelTempo_RateButtons_HoldTheMultiplyAndDivideCommandsOfTheMasterBeat()
    {
        var provider = TestServiceProviderFactory.Create();
        var masterBeat = provider.GetRequiredService<MasterBeat>();
        var view = new CMiX.Studio.Avalonia.Views.Tempo.PanelTempo { DataContext = provider.GetRequiredService<CMiX.Studio.Avalonia.Tempo.MasterBeatTempo>() };
        Show(view);

        var commands = CommandsOf(view);

        Assert.Contains(masterBeat.MultiplyCommand, commands);
        Assert.Contains(masterBeat.DivideCommand, commands);
    }

    [AvaloniaFact]
    public void CurveModulator_TriggerButton_HoldsTheClickCommandOfPlay()
    {
        var blur = (Blur)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Blur));
        blur.ModulatorManager.AddItem(typeof(CurveModulator));
        var modulator = (CurveModulator)blur.ModulatorManager.SelectedItem;
        var view = new CMiX.Studio.Avalonia.Views.CurveModulator { DataContext = modulator };
        Show(view);

        var button = view.FindControl<Button>("triggerButton")!;

        Assert.Same(modulator.Play.ClickCommand, button.Command);
    }

    [AvaloniaFact]
    public void SettingsSyncConnection_RevertButton_HoldsTheLoadConnectionCommand()
    {
        var viewModel = TestServiceProviderFactory.Create().GetRequiredService<SyncSetup>();
        var view = new CMiX.Studio.Avalonia.Views.Shell.Networking.SettingsSyncConnection { DataContext = viewModel };
        Show(view);

        var button = view.FindControl<Button>("revertButton")!;

        Assert.Same(viewModel.LoadConnectionCommand, button.Command);
    }

    [AvaloniaFact]
    public void ButtonSyncStatus_ResolveSyncEntries_HoldThePushAndPullCommands()
    {
        var provider = TestServiceProviderFactory.Create();
        var viewModel = provider.GetRequiredService<SyncSetup>();
        var status = provider.GetRequiredService<NetworkStatus>();
        status.CanResolveSync = true;
        var view = new CMiX.Studio.Avalonia.Views.Shell.Networking.ButtonSyncStatus { DataContext = status };
        Show(view);
        var syncButton = view.FindControl<Button>("syncButton")!;
        syncButton.Flyout!.ShowAt(syncButton);
        Dispatcher.UIThread.RunJobs();

        var entries = ((MenuFlyout)syncButton.Flyout).Items.OfType<MenuItem>().ToList();

        Assert.Equal([viewModel.Peer.PushCommand, viewModel.PullCommand], entries.Select(entry => entry.Command));
        syncButton.Flyout.Hide();
    }

    [AvaloniaFact]
    public void Show_TheWindowButtons_HoldTheWindowCommands()
    {
        var (_, window, _) = windows.ShowMainWindow();
        var buttons = window.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Shell.Windows.ToolbarWindow>().Single();
        var commands = window.WindowCommands;

        Assert.Equal(
            new ICommand?[] { commands.CloseWindowCommand, commands.MaximizeWindowCommand, commands.MinimizeWindowCommand },
            CommandsOf(buttons));
    }

    [AvaloniaFact]
    public void PanelLog_TheEntry_HoldsTheShowLogCommand()
    {
        var log = TestServiceProviderFactory.Create().GetRequiredService<CMiX.Studio.Avalonia.Shell.Logs.Log>();
        var view = new CMiX.Studio.Avalonia.Views.Shell.Logs.PanelLog { DataContext = log };
        Show(view);

        var entry = view.FindControl<Button>("latestEntry")!;

        Assert.Same(log.ShowLogCommand, entry.Command);
    }

    [AvaloniaFact]
    public void SelectorPreset_PickOfAnEntry_AppliesThePreset()
    {
        var provider = TestServiceProviderFactory.Create();
        var compositions = provider.GetRequiredService<PrefabManager>();
        compositions.AddItem(typeof(Composition));
        var layers = ((Composition)compositions.SelectedItem).LayerManager;
        layers.AddItem(typeof(Layer));
        var filters = ((Layer)layers.SelectedItem).TextureModifierManager;
        filters.AddItem(typeof(Mosaic));
        var view = new CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier { DataContext = filters, Caption = "Add", AddContent = new Button() };
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 800 });
        CMiX.Studio.Avalonia.Views.Shell.Windows.WindowContext.SetContext(window, provider.GetRequiredService<CMiX.Studio.Avalonia.Views.Shell.Windows.WindowContext>());
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var selector = view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Presets.SelectorPreset>().Single();
        Assert.Same(selector.ShaderPreset?.Groups, selector.List.Groups);
        var group = selector.List.Groups!.First();

        selector.List.Pick(group, group.Items.Single(item => item.Text == "Dots"), KeyModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Dots", ((Mosaic)filters.ManagerData.Items[0]).PresetName.Value);
    }

    [AvaloniaFact]
    public void SelectorPreset_BinOfAUserEntry_RunsTheRemovePresetCommand()
    {
        using var presetsRoot = TempFolder.Create("presets");
        var provider = TestServiceProviderFactory.Create(services =>
            services.AddSingleton(_ => new PresetFiles(presetsRoot.Path)));
        var compositions = provider.GetRequiredService<PrefabManager>();
        compositions.AddItem(typeof(Composition));
        var layers = ((Composition)compositions.SelectedItem).LayerManager;
        layers.AddItem(typeof(Layer));
        var filters = ((Layer)layers.SelectedItem).TextureModifierManager;
        filters.AddItem(typeof(Mosaic));
        var view = new CMiX.Studio.Avalonia.Views.Modulation.ListCardModifier { DataContext = filters, Caption = "Add", AddContent = new Button() };
        var window = windows.Add(new Window { Content = view, Width = 400, Height = 800 });
        CMiX.Studio.Avalonia.Views.Shell.Windows.WindowContext.SetContext(window, provider.GetRequiredService<CMiX.Studio.Avalonia.Views.Shell.Windows.WindowContext>());
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var selector = view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Presets.SelectorPreset>().Single();
        selector.ShaderPreset!.TrySavePreset("Mine");
        selector.Toggle.Open();
        Dispatcher.UIThread.RunJobs();
        var mine = selector.ShaderPreset.CurrentPreset!;

        var bin = selector.List.EntryOf(selector.List.Groups!.Single().Items.Single(item => item.Text == "Mine"))!
            .GetVisualDescendants().OfType<CMiX.UI.Controls.Buttons.ButtonIcon>().Single();

        Assert.Same(selector.ShaderPreset.RemovePresetCommand, bin.Command);
        Assert.Same(mine, bin.CommandParameter);
    }
}
