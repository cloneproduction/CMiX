// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Panels;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The tabs of the requested side select the Settings tab, and for the shortcuts they open the Shortcuts section.
    public class PanelMainTabsTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (MainWindow Window, MainViewModel ViewModel) Show(PanelChoice left, PanelChoice right)
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            viewModel.PickLeftPanelCommand.Execute(left);
            viewModel.PickRightPanelCommand.Execute(right);
            TestServiceProviderFactory.Pump();
            return (window, viewModel);
        }

        private static PanelMainTabs TabsOf(MainWindow window, PanelSidePosition position) =>
            window.GetVisualDescendants().OfType<PanelSide>().Single(side => side.Position == position)
                .GetVisualDescendants().OfType<PanelMainTabs>().Single();

        private static TabItem SelectedTabOf(PanelMainTabs tabs) =>
            (TabItem)tabs.FindControl<TabControl>("mainTabs")!.SelectedItem!;

        private static ExpanderIndented ShortcutsOf(PanelMainTabs tabs) =>
            tabs.FindControl<TabSettings>("settingsPanel")!.FindControl<ExpanderIndented>("shortcutsExpander")!;

        [AvaloniaFact]
        public void ShowSettingsCommand_ByDefault_SelectsTheSettingsTabOnTheRight()
        {
            var (window, viewModel) = Show(PanelChoice.Tree, PanelChoice.Tabs);

            viewModel.ShowSettingsCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            var tabs = TabsOf(window, PanelSidePosition.Right);
            Assert.Equal("settingsTab", SelectedTabOf(tabs).Name);
            Assert.False(ShortcutsOf(tabs).IsExpanded);
        }

        [AvaloniaFact]
        public void ShowShortcutsCommand_ByDefault_SelectsTheSettingsTabAndOpensTheShortcutsInView()
        {
            var (window, viewModel) = Show(PanelChoice.Tree, PanelChoice.Tabs);

            viewModel.ShowShortcutsCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            var tabs = TabsOf(window, PanelSidePosition.Right);
            var expander = ShortcutsOf(tabs);
            Assert.Equal("settingsTab", SelectedTabOf(tabs).Name);
            Assert.True(expander.IsExpanded);
            Assert.True(expander.IsEffectivelyVisible);

            var scroller = expander.FindAncestorOfType<ScrollViewer>()!;
            var top = expander.TranslatePoint(new Point(0, 0), scroller)!.Value.Y;
            Assert.InRange(top, 0, scroller.Viewport.Height);
        }

        [AvaloniaFact]
        public void ShowShortcutsCommand_BothSidesShowTheTabs_OnlyTheLeftTabsAnswer()
        {
            var (window, viewModel) = Show(PanelChoice.Tabs, PanelChoice.Tabs);

            viewModel.ShowShortcutsCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            var left = TabsOf(window, PanelSidePosition.Left);
            var right = TabsOf(window, PanelSidePosition.Right);
            Assert.Equal("settingsTab", SelectedTabOf(left).Name);
            Assert.True(ShortcutsOf(left).IsExpanded);
            Assert.Equal("inspectorTab", SelectedTabOf(right).Name);
            Assert.False(ShortcutsOf(right).IsExpanded);
        }

        [AvaloniaFact]
        public void ShowShortcutsCommand_NoSideShowsTheTabs_OpensTheShortcutsInTheNewTabsOnTheRight()
        {
            var (window, viewModel) = Show(PanelChoice.Tree, PanelChoice.Assets);

            viewModel.ShowShortcutsCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            var tabs = TabsOf(window, PanelSidePosition.Right);
            Assert.Equal("settingsTab", SelectedTabOf(tabs).Name);
            Assert.True(ShortcutsOf(tabs).IsExpanded);
        }
    }
}
