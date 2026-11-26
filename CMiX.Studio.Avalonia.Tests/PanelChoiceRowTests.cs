// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The View menu shows one row per choice for each side of the window. The row of the current choice is checked.
    public class PanelChoiceRowTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static List<PanelChoice> CheckedOf(IReadOnlyList<PanelChoiceRow> rows) =>
            rows.Where(row => row.IsChecked).Select(row => row.Choice).ToList();

        private static List<PanelSide> SidesOf(MainWindow window) =>
            window.GetVisualDescendants().OfType<PanelSide>().OrderBy(side => side.TranslatePoint(new Point(0, 0), window)!.Value.X).ToList();

        [AvaloniaFact]
        public void Rows_ByDefault_CheckTheTreeLeftAndTheTabsRight()
        {
            var (_, _, viewModel) = windows.ShowMainWindow();

            Assert.Equal(PanelChoice.All, viewModel.LeftPanelRows.Select(row => row.Choice));
            Assert.Equal(PanelChoice.All, viewModel.RightPanelRows.Select(row => row.Choice));
            Assert.Equal(new[] { PanelChoice.Tree }, CheckedOf(viewModel.LeftPanelRows));
            Assert.Equal(new[] { PanelChoice.Tabs }, CheckedOf(viewModel.RightPanelRows));
        }

        [AvaloniaFact]
        public void PickCommand_AChoice_SetsThePanelOfItsSideAndChecksItsRow()
        {
            var (_, _, viewModel) = windows.ShowMainWindow();

            viewModel.PickLeftPanelCommand.Execute(PanelChoice.Assets);
            viewModel.PickRightPanelCommand.Execute(PanelChoice.Tree);

            Assert.Same(PanelChoice.Assets, viewModel.LeftPanel);
            Assert.Same(PanelChoice.Tree, viewModel.RightPanel);
            Assert.Equal(new[] { PanelChoice.Assets }, CheckedOf(viewModel.LeftPanelRows));
            Assert.Equal(new[] { PanelChoice.Tree }, CheckedOf(viewModel.RightPanelRows));
        }

        [AvaloniaFact]
        public void PickCommand_TheSameChoiceOnBothSides_ShowsItOnBothSides()
        {
            var (_, _, viewModel) = windows.ShowMainWindow();

            viewModel.PickRightPanelCommand.Execute(PanelChoice.Tree);

            Assert.Same(PanelChoice.Tree, viewModel.LeftPanel);
            Assert.Same(PanelChoice.Tree, viewModel.RightPanel);
            Assert.Equal(new[] { PanelChoice.Tree }, CheckedOf(viewModel.LeftPanelRows));
            Assert.Equal(new[] { PanelChoice.Tree }, CheckedOf(viewModel.RightPanelRows));
        }

        [AvaloniaFact]
        public void PickCommand_FromTheMenuOrThePanelSide_KeepsBothInStep()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            TestServiceProviderFactory.Pump();
            var left = SidesOf(window)[0];

            left.PickCommand.Execute(PanelChoice.Tabs);
            TestServiceProviderFactory.Pump();
            Assert.Same(PanelChoice.Tabs, viewModel.LeftPanel);
            Assert.Equal(new[] { PanelChoice.Tabs }, CheckedOf(viewModel.LeftPanelRows));

            viewModel.PickLeftPanelCommand.Execute(PanelChoice.Assets);
            TestServiceProviderFactory.Pump();
            Assert.Same(PanelChoice.Assets, left.Choice);
            Assert.Equal(new[] { PanelChoice.Assets }, CheckedOf(viewModel.LeftPanelRows));
        }
    }
}
