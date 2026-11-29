// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using CMiX.Studio.Avalonia.ViewModels;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The settings show in a side panel: a side that shows them keeps them, else the right side shows them.
    public class MainViewModelTests : IDisposable
    {
        private readonly TestWindows windows = new();
        private readonly TempFolder temp = new("mainviewmodel");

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
            viewModel.LeftPanel = left;
            viewModel.RightPanel = right;
            TestServiceProviderFactory.Pump();
            return viewModel;
        }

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

            Assert.Same(PanelChoice.Tree, viewModel.LeftPanel);
            Assert.Same(PanelChoice.Inspector, viewModel.RightPanel);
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

            Assert.Same(PanelChoice.Assets, viewModel.LeftPanel);
            Assert.Same(PanelChoice.Tree, viewModel.RightPanel);
        }

        [AvaloniaFact]
        public void Panels_SavedNamesThatNoChoiceHas_AreTheTreeLeftAndTheInspectorRight()
        {
            var (viewModel, _) = ShowWithSettingsFile(new InterfaceSettings { LeftPanel = "Timeline", RightPanel = null! });

            Assert.Same(PanelChoice.Tree, viewModel.LeftPanel);
            Assert.Same(PanelChoice.Inspector, viewModel.RightPanel);
        }

        [AvaloniaFact]
        public void LeftPanel_Changed_IsSavedAndKeepsTheOtherInterfaceSettings()
        {
            var (viewModel, file) = ShowWithSettingsFile(new InterfaceSettings { ShowKeyHints = false, RightPanel = "Settings", LeftColumnShare = 0.4 });

            viewModel.LeftPanel = PanelChoice.Tabs;
            file.SaveCurrent();

            var saved = file.Load().Interface;
            Assert.Equal("Tabs", saved.LeftPanel);
            Assert.Equal("Settings", saved.RightPanel);
            Assert.False(saved.ShowKeyHints);
            Assert.Equal(0.4, saved.LeftColumnShare);
        }

        [AvaloniaFact]
        public void LeftPanel_InterfaceStateChanges_RaisesPropertyChanged()
        {
            var (_, _, viewModel) = windows.ShowMainWindow();
            var raised = new List<string?>();
            viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

            viewModel.Interface.LeftPanel = PanelChoice.Assets.Name;

            Assert.Contains(nameof(MainViewModel.LeftPanel), raised);
            Assert.DoesNotContain(nameof(MainViewModel.RightPanel), raised);
            Assert.Same(PanelChoice.Assets, viewModel.LeftPanel);
        }

        [AvaloniaFact]
        public void ShowSettingsCommand_TheTreeAndTheInspector_SavesTheSettingsOnTheRight()
        {
            var (viewModel, file) = ShowWithSettingsFile(new InterfaceSettings());

            viewModel.ShowSettingsCommand.Execute(null);
            file.SaveCurrent();

            Assert.Equal("Tree", file.Load().Interface.LeftPanel);
            Assert.Equal("Settings", file.Load().Interface.RightPanel);
        }

        [AvaloniaTheory]
        [MemberData(nameof(Sides))]
        public void ShowSettingsCommand_ThePanelsOfTheSides_ShowsTheSettingsOnOneSide(string left, string right, string expectedLeft, string expectedRight)
        {
            var viewModel = Show(ChoiceOf(left), ChoiceOf(right));

            viewModel.ShowSettingsCommand.Execute(null);

            Assert.Same(ChoiceOf(expectedLeft), viewModel.LeftPanel);
            Assert.Same(ChoiceOf(expectedRight), viewModel.RightPanel);
            Assert.False(viewModel.SettingsShortcut.IsSectionOpen);
        }

        [AvaloniaTheory]
        [MemberData(nameof(Sides))]
        public void ShowShortcutsCommand_ThePanelsOfTheSides_ShowsTheSettingsAndOpensTheShortcuts(string left, string right, string expectedLeft, string expectedRight)
        {
            var viewModel = Show(ChoiceOf(left), ChoiceOf(right));

            viewModel.ShowShortcutsCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            Assert.Same(ChoiceOf(expectedLeft), viewModel.LeftPanel);
            Assert.Same(ChoiceOf(expectedRight), viewModel.RightPanel);
            Assert.True(viewModel.SettingsShortcut.IsSectionOpen);
        }
    }
}
