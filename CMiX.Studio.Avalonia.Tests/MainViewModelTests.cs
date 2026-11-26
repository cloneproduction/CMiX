// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The settings and the shortcuts show in the tabs of a side: the left side when it shows the tabs, else the right side.
    public class MainViewModelTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private MainViewModel Show(PanelChoice left, PanelChoice right)
        {
            var (_, _, viewModel) = windows.ShowMainWindow();
            viewModel.PickLeftPanelCommand.Execute(left);
            viewModel.PickRightPanelCommand.Execute(right);
            TestServiceProviderFactory.Pump();
            return viewModel;
        }

        public static TheoryData<string, string, PanelSidePosition> Sides => new()
        {
            { "Tree", "Tabs", PanelSidePosition.Right },
            { "Tabs", "Tree", PanelSidePosition.Left },
            { "Tabs", "Tabs", PanelSidePosition.Left },
            { "Tree", "Assets", PanelSidePosition.Right },
            { "Assets", "Tree", PanelSidePosition.Right },
        };

        private static PanelChoice ChoiceOf(string name) => PanelChoice.All.Single(choice => choice.Name == name);

        [AvaloniaTheory]
        [MemberData(nameof(Sides))]
        public void ShowSettingsCommand_ThePanelsOfTheSides_RequestsTheSideOfTheTabs(string left, string right, PanelSidePosition expected)
        {
            var viewModel = Show(ChoiceOf(left), ChoiceOf(right));
            var requested = new List<PanelSidePosition>();
            viewModel.SettingsShowRequested += (_, position) => requested.Add(position);

            viewModel.ShowSettingsCommand.Execute(null);

            Assert.Equal(new[] { expected }, requested);
        }

        [AvaloniaTheory]
        [MemberData(nameof(Sides))]
        public void ShowShortcutsCommand_ThePanelsOfTheSides_RequestsTheSideOfTheTabs(string left, string right, PanelSidePosition expected)
        {
            var viewModel = Show(ChoiceOf(left), ChoiceOf(right));
            var requested = new List<PanelSidePosition>();
            viewModel.ShortcutsShowRequested += (_, position) => requested.Add(position);

            viewModel.ShowShortcutsCommand.Execute(null);

            Assert.Equal(new[] { expected }, requested);
        }

        [AvaloniaFact]
        public void ShowSettingsCommand_NoSideShowsTheTabs_ShowsTheTabsOnTheRightAndKeepsTheLeft()
        {
            var viewModel = Show(PanelChoice.Assets, PanelChoice.Tree);

            viewModel.ShowSettingsCommand.Execute(null);

            Assert.Same(PanelChoice.Assets, viewModel.LeftPanel);
            Assert.Same(PanelChoice.Tabs, viewModel.RightPanel);
        }

        [AvaloniaFact]
        public void ShowSettingsCommand_TheLeftShowsTheTabs_KeepsBothSides()
        {
            var viewModel = Show(PanelChoice.Tabs, PanelChoice.Assets);

            viewModel.ShowSettingsCommand.Execute(null);

            Assert.Same(PanelChoice.Tabs, viewModel.LeftPanel);
            Assert.Same(PanelChoice.Assets, viewModel.RightPanel);
        }
    }
}
