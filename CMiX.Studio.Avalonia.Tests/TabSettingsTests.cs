// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views.Areas;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views.Windows;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The Settings tab: its panels, the closed Shortcuts panel and the key hints toggle.
    public class TabSettingsTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        [AvaloniaFact]
        public void Show_TheTab_HasTheOutputMappingsTheRedisAddressesTheInterfaceAndTheShortcuts()
        {
            var tab = new TabSettings();
            var window = windows.Add(new Window { Content = tab, Width = 400, Height = 400 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var headers = tab.GetVisualDescendants().OfType<ExpanderIndented>()
                .Where(expander => expander.IsEffectivelyVisible)
                .Select(expander => expander.Header);

            Assert.Equal(new object[] { "Output Mappings", "Redis Addresses", "Interface", "Shortcuts" }, headers);
        }

        [AvaloniaFact]
        public void Show_TheTab_HasTheShortcutsExpanderClosed()
        {
            (_, var mainWindow, var viewModel) = windows.ShowMainWindow();
            TestServiceProviderFactory.ShowChoice(mainWindow, PanelChoice.Settings, PanelSidePosition.Right);

            var tab = mainWindow.GetVisualDescendants().OfType<TabSettings>().Single();
            var expander = tab.GetVisualDescendants().OfType<ExpanderIndented>().Single(e => Equals(e.Header, "Shortcuts"));

            Assert.False(expander.IsExpanded);

            // A closed expander does not attach its content. The binding resolves when it opens.
            expander.IsExpanded = true;
            TestServiceProviderFactory.Pump();
            Assert.Same(viewModel.SettingsShortcut, ((Control)expander.Content!).DataContext);
        }

        [AvaloniaFact]
        public void Show_TheTab_HasTheKeyHintsToggleOnTheInterfaceOptions()
        {
            var (provider, mainWindow, viewModel) = windows.ShowMainWindow();
            TestServiceProviderFactory.ShowChoice(mainWindow, PanelChoice.Settings, PanelSidePosition.Right);

            var tab = mainWindow.GetVisualDescendants().OfType<TabSettings>().Single();
            var toggle = tab.GetVisualDescendants().OfType<ToggleButtonCaptioned>().Single(t => t.Name == "showKeyHintsToggle");

            Assert.Same(provider.GetRequiredService<InterfaceState>(), viewModel.Interface);
            Assert.True(toggle.IsChecked);

            toggle.IsChecked = false;
            TestServiceProviderFactory.Pump();

            Assert.False(viewModel.Interface.ShowKeyHints);
            Assert.False(mainWindow.GetVisualDescendants().OfType<PanelProjectTree>().First().HintStrip.IsVisible);
        }

        private static ExpanderIndented ShortcutsOf(MainWindow window, PanelSidePosition position)
        {
            return TestServiceProviderFactory.PanelSideAt(window, position)
                .GetVisualDescendants().OfType<TabSettings>().Single()
                .GetVisualDescendants().OfType<ExpanderIndented>().Single(expander => Equals(expander.Header, "Shortcuts"));
        }

        [AvaloniaFact]
        public void ShowSettingsCommand_ByDefault_ShowsTheSettingsOnTheRightWithTheShortcutsClosed()
        {
            (_, var window, var viewModel) = windows.ShowMainWindow();

            viewModel.ShowSettingsCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            Assert.False(ShortcutsOf(window, PanelSidePosition.Right).IsExpanded);
        }

        [AvaloniaFact]
        public void ShowShortcutsCommand_ByDefault_OpensTheShortcutsOfTheNewSettingsInView()
        {
            (_, var window, var viewModel) = windows.ShowMainWindow();

            viewModel.ShowShortcutsCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            var expander = ShortcutsOf(window, PanelSidePosition.Right);
            Assert.True(expander.IsExpanded);
            Assert.True(expander.IsEffectivelyVisible);
            var scroller = expander.FindAncestorOfType<ScrollViewer>()!;
            var top = expander.TranslatePoint(new Point(0, 0), scroller)!.Value.Y;
            Assert.InRange(top, 0, scroller.Viewport.Height);
            Assert.True(viewModel.SettingsShortcut.IsSectionOpen);
        }

        [AvaloniaFact]
        public void Click_TheHeaderOfAnOpenSection_ClosesTheState()
        {
            (_, var window, var viewModel) = windows.ShowMainWindow();
            viewModel.ShowShortcutsCommand.Execute(null);
            TestServiceProviderFactory.Pump();
            var expander = ShortcutsOf(window, PanelSidePosition.Right);
            var header = expander.GetVisualDescendants().OfType<ToggleButton>().First(toggle => toggle.Name == "PART_toggle");

            window.Click(header);
            TestServiceProviderFactory.Pump();

            Assert.False(viewModel.SettingsShortcut.IsSectionOpen);
            Assert.False(expander.IsExpanded);
        }

        [AvaloniaFact]
        public void ShowShortcutsCommand_TheLeftShowsTheSettings_OpensTheShortcutsThereAndKeepsTheRight()
        {
            (_, var window, var viewModel) = windows.ShowMainWindow();
            TestServiceProviderFactory.ShowChoice(window, PanelChoice.Settings, PanelSidePosition.Left);

            viewModel.ShowShortcutsCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            Assert.True(ShortcutsOf(window, PanelSidePosition.Left).IsExpanded);
            Assert.Same(PanelChoice.Inspector, TestServiceProviderFactory.ChoiceAt(viewModel, PanelSidePosition.Right));
        }
    }
}
