// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The settings show in a side panel: a side that shows them keeps them, else the right side shows them.
    public class MainViewModelTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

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

        [AvaloniaTheory]
        [MemberData(nameof(Sides))]
        public void ShowSettingsCommand_ThePanelsOfTheSides_ShowsTheSettingsOnOneSide(string left, string right, string expectedLeft, string expectedRight)
        {
            var viewModel = Show(ChoiceOf(left), ChoiceOf(right));

            viewModel.ShowSettingsCommand.Execute(null);

            Assert.Same(ChoiceOf(expectedLeft), viewModel.LeftPanel);
            Assert.Same(ChoiceOf(expectedRight), viewModel.RightPanel);
            Assert.False(viewModel.IsShortcutsSectionRequested);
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
            Assert.False(viewModel.IsShortcutsSectionRequested);
        }
    }
}
