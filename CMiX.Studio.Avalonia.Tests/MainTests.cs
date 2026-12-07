// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.UI.Areas;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The main view model: the panels of the areas and the shortcut table.
    public class MainTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static PanelChoice LeftOf(Main viewModel) => TestServiceProviderFactory.ChoiceAt(viewModel, PanelSidePosition.Left);

        private static PanelChoice RightOf(Main viewModel) => TestServiceProviderFactory.ChoiceAt(viewModel, PanelSidePosition.Right);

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

            Assert.Same(provider.GetRequiredService<ShortcutTable>(), viewModel.SettingsShortcut);
        }

        [AvaloniaFact]
        public void Areas_InterfaceStateChanges_RaisesPropertyChanged()
        {
            var (_, _, viewModel) = windows.ShowMainWindow();
            var raised = new List<string?>();
            viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);
            var areas = new AreaTree(new AreaLeaf(PanelChoice.Assets.Name));

            viewModel.Interface.Areas = areas;

            Assert.Contains(nameof(Main.Areas), raised);
            Assert.Same(areas, viewModel.Areas);
        }
    }
}
