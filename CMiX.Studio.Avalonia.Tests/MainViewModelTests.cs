// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.UI.Areas;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests
{
    // The settings show in an area: an area that shows them keeps them, else the last area shows them.
    public class MainViewModelTests : IDisposable
    {
        private readonly TestWindows windows = new();
        private readonly TempFolder temp = TempFolder.Create("mainviewmodel");

        public void Dispose()
        {
            windows.Dispose();
            temp.Dispose();
        }

        // The interface settings read from and saved to a file in the temp folder.
        private (MainViewModel ViewModel, StudioSettingsFile File) ShowWithSettingsFile(InterfaceSettings saved)
        {
            var file = new StudioSettingsFile(temp.PathOf(StudioSettings.FileName));
            file.Save(new StudioSettings { Interface = saved });
            var (_, _, viewModel) = windows.ShowMainWindow(services => services.AddSingleton(_ =>
            {
                var state = new InterfaceState(file);
                state.Load();
                return state;
            }));
            return (viewModel, file);
        }

        private MainViewModel Show(PanelChoice left, PanelChoice right)
        {
            var (_, _, viewModel) = windows.ShowMainWindow();
            TestServiceProviderFactory.ShowChoice(viewModel, left, PanelSidePosition.Left);
            TestServiceProviderFactory.ShowChoice(viewModel, right, PanelSidePosition.Right);
            return viewModel;
        }

        private static PanelChoice LeftOf(MainViewModel viewModel) => TestServiceProviderFactory.ChoiceAt(viewModel, PanelSidePosition.Left);

        private static PanelChoice RightOf(MainViewModel viewModel) => TestServiceProviderFactory.ChoiceAt(viewModel, PanelSidePosition.Right);

        private static PanelChoice ChoiceOf(string name) => PanelChoice.All.Single(choice => choice.Name == name);

        // The panels of the two sides before the command, and after it.
        public static TheoryData<string, string, string, string> Sides => new()
        {
            { "Tree", "Inspector", "Tree", "Settings" },
            { "Tree", "Tabs", "Tree", "Settings" },
            { "Settings", "Tree", "Settings", "Tree" },
            { "Tree", "Settings", "Tree", "Settings" },
            { "Settings", "Settings", "Settings", "Settings" },
            { "Assets", "Tree", "Assets", "Settings" },
        };

        [AvaloniaFact]
        public void Panels_ByDefault_AreTheTreeLeftAndTheInspectorRight()
        {
            var (_, _, viewModel) = windows.ShowMainWindow();

            Assert.Same(PanelChoice.Tree, LeftOf(viewModel));
            Assert.Same(PanelChoice.Inspector, RightOf(viewModel));
        }

        [AvaloniaFact]
        public void ShortcutSettings_FromAddCMiXStudio_IsTheSingletonOfTheContainer()
        {
            var (provider, _, viewModel) = windows.ShowMainWindow();

            Assert.Same(provider.GetRequiredService<SettingsShortcutViewModel>(), viewModel.SettingsShortcut);
        }

        [AvaloniaFact]
        public void Panels_SavedChoices_ComeBack()
        {
            var (viewModel, _) = ShowWithSettingsFile(new InterfaceSettings { LeftPanel = "Assets", RightPanel = "Tree" });

            Assert.Same(PanelChoice.Assets, LeftOf(viewModel));
            Assert.Same(PanelChoice.Tree, RightOf(viewModel));
        }

        [AvaloniaFact]
        public void Panels_SavedNamesThatNoChoiceHas_AreTheTreeLeftAndTheInspectorRight()
        {
            var (viewModel, _) = ShowWithSettingsFile(new InterfaceSettings { LeftPanel = "Timeline", RightPanel = null! });

            Assert.Same(PanelChoice.Tree, LeftOf(viewModel));
            Assert.Same(PanelChoice.Inspector, RightOf(viewModel));
        }

        [AvaloniaFact]
        public void Areas_InterfaceStateChanges_RaisesPropertyChanged()
        {
            var (_, _, viewModel) = windows.ShowMainWindow();
            var raised = new List<string?>();
            viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);
            var areas = new AreaTree(new AreaLeaf(PanelChoice.Assets.Name));

            viewModel.Interface.Areas = areas;

            Assert.Contains(nameof(MainViewModel.Areas), raised);
            Assert.Same(areas, viewModel.Areas);
        }

        [AvaloniaFact]
        public void ShowSettingsCommand_TheTreeAndTheInspector_SavesTheSettingsInTheSecondArea()
        {
            var (viewModel, file) = ShowWithSettingsFile(new InterfaceSettings());

            viewModel.ShowSettingsCommand.Execute(null);
            file.SaveCurrent();

            var sidePanels = file.Load().Interface.Areas!.Second!;
            Assert.Equal("Tree", sidePanels.First!.Choice);
            Assert.Equal("Settings", sidePanels.Second!.Choice);
        }

        [AvaloniaFact]
        public void ShowSettingsCommand_FourAreas_ShowsTheSettingsInTheLastArea()
        {
            var (_, _, viewModel) = windows.ShowMainWindow();
            var leaves = viewModel.Areas.Leaves();
            viewModel.Areas.SplitArea(leaves[1], SplitDirection.Vertical);

            viewModel.ShowSettingsCommand.Execute(null);

            Assert.Equal(new[] { "Tempo", "Tree", "Tree", "Settings" }, viewModel.Areas.Leaves().Select(leaf => leaf.Key));
        }

        [AvaloniaFact]
        public void ShowSettingsCommand_AnAreaThatShowsTheSettings_KeepsEveryArea()
        {
            var (_, _, viewModel) = windows.ShowMainWindow();
            var leaves = viewModel.Areas.Leaves();
            var split = viewModel.Areas.SplitArea(leaves[1], SplitDirection.Vertical);
            ((AreaLeaf)split.Second).Key = PanelChoice.Settings.Name;

            viewModel.ShowSettingsCommand.Execute(null);

            Assert.Equal(new[] { "Tempo", "Tree", "Settings", "Inspector" }, viewModel.Areas.Leaves().Select(leaf => leaf.Key));
        }

        [AvaloniaTheory]
        [MemberData(nameof(Sides))]
        public void ShowSettingsCommand_ThePanelsOfTheSides_ShowsTheSettingsOnOneSide(string left, string right, string expectedLeft, string expectedRight)
        {
            var viewModel = Show(ChoiceOf(left), ChoiceOf(right));

            viewModel.ShowSettingsCommand.Execute(null);

            Assert.Same(ChoiceOf(expectedLeft), LeftOf(viewModel));
            Assert.Same(ChoiceOf(expectedRight), RightOf(viewModel));
            Assert.False(viewModel.SettingsShortcut.IsSectionOpen);
        }

        [AvaloniaTheory]
        [MemberData(nameof(Sides))]
        public void ShowShortcutsCommand_ThePanelsOfTheSides_ShowsTheSettingsAndOpensTheShortcuts(string left, string right, string expectedLeft, string expectedRight)
        {
            var viewModel = Show(ChoiceOf(left), ChoiceOf(right));

            viewModel.ShowShortcutsCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            Assert.Same(ChoiceOf(expectedLeft), LeftOf(viewModel));
            Assert.Same(ChoiceOf(expectedRight), RightOf(viewModel));
            Assert.True(viewModel.SettingsShortcut.IsSectionOpen);
        }
    }
}
