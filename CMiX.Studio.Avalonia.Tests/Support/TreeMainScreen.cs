// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.VisualTree;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.Areas;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.Studio.Avalonia.Windows;
using Microsoft.Extensions.DependencyInjection;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Support
{
    // The main window with one composition of empty layers, all entries open. The tree moves its entries with no animation.
    internal record TreeMainScreen(IServiceProvider Provider, CMiX.Studio.Avalonia.Views.Windows.MainWindow Window, Main ViewModel)
    {
        public ProjectTree Tree => ViewModel.ProjectTree;
        public PanelProjectTree View => Window.GetVisualDescendants().OfType<PanelProjectTree>().Single();
        public Composition Composition => (Composition)ViewModel.Project.CompositionManager.ManagerData.Items[0];
        public TreeNode CompositionNode => Tree.CompositionNodes()[0];
        public TreeNode LayerNode(int index) => CompositionNode.Children[0].Children[index];
        public Layer Layer(int index) => (Layer)Composition.LayerManager.ManagerData.Items[index];
        public UndoManager Undo => Provider.GetRequiredService<UndoManager>();

        // The fill adds items to the composition before the entries open. The panel replaces the left panel.
        public static TreeMainScreen Show(TestWindows windows, int layers = 3, Action<Composition>? fill = null, PanelChoice? panel = null)
        {
            var (provider, window, viewModel) = windows.ShowMainWindow();
            if (panel is not null)
                TestServiceProviderFactory.ShowChoice(viewModel, panel, PanelSidePosition.Left);
            viewModel.Project.CompositionManager.AddItem(typeof(Composition));
            var composition = (Composition)viewModel.Project.CompositionManager.ManagerData.Items[0];
            for (var i = 0; i < layers; i++)
                composition.LayerManager.AddItem(typeof(Layer));
            fill?.Invoke(composition);
            TestServiceProviderFactory.Pump();
            TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
            TestServiceProviderFactory.Pump();
            foreach (var view in window.GetVisualDescendants().OfType<PanelProjectTree>())
                view.Entries.MoveDuration = TimeSpan.Zero;
            return new TreeMainScreen(provider, window, viewModel);
        }
    }
}
