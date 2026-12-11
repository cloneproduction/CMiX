// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Areas;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Areas;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Windows;
using CMiX.UI.Controls.Texts;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Echo = CMiX.Core.Texturing.Filters.Echo;

namespace CMiX.Studio.Avalonia.Tests.Tree.Views
{
    // The tree in the side panels: attach and detach, and the active view of two views. One request of the tree has one answer:
    // the active view answers it (ProjectTree.IsActiveView: the view with the focus in its entries, else the view with the focus in its
    // side panel, else the view under the pointer, else the first view).
    public class PanelProjectTreeTests : IDisposable
    {
        private Window? window;
        private readonly TestWindows windows = new();

        public void Dispose()
        {
            window?.Close();
            windows.Dispose();
        }

        [AvaloniaFact]
        public void Show_ByDefault_ShowsOnePanelProjectTreeOfTheProjectTree()
        {
            (_, var mainWindow, var viewModel) = windows.ShowMainWindow();
            window = mainWindow;
            TestServiceProviderFactory.Pump();

            Assert.Equal(PanelChoice.Tree, TestServiceProviderFactory.ChoiceAt(viewModel, PanelSidePosition.Left));
            var view = Assert.Single(mainWindow.GetVisualDescendants().OfType<PanelProjectTree>());
            Assert.Same(viewModel.ProjectTree, view.DataContext);
        }

        [AvaloniaFact]
        public void ShowChoice_TheTreeOnTheRight_ShowsTwoPanelProjectTreesOfOneProjectTree()
        {
            (_, var mainWindow, var viewModel) = windows.ShowMainWindow();
            window = mainWindow;

            TestServiceProviderFactory.ShowChoice(viewModel, PanelChoice.Tree, PanelSidePosition.Right);
            TestServiceProviderFactory.Pump();

            var views = mainWindow.GetVisualDescendants().OfType<PanelProjectTree>().ToList();
            Assert.Equal(2, views.Count);
            Assert.All(views, view => Assert.Same(viewModel.ProjectTree, view.DataContext));
        }

        [AvaloniaFact]
        public void OnAttachedToVisualTree_TheOnlyView_IsTheActiveViewOfTheTree()
        {
            var scene = CreateScene();

            (window, var view) = TreeTestScreen.Show(scene.Tree, 400, 600);

            Assert.True(view.IsActiveView);
            Assert.NotNull(scene.Tree.Views.ActiveView());
        }

        [AvaloniaFact]
        public void OnDetachedFromVisualTree_TheOnlyView_LeavesTheTreeWithNoView()
        {
            var scene = CreateScene();
            (window, var view) = TreeTestScreen.Show(scene.Tree, 400, 600);

            window.Content = null;
            Dispatcher.UIThread.RunJobs();

            Assert.False(view.IsActiveView);
            Assert.Null(scene.Tree.Views.ActiveView());
        }

        [AvaloniaFact]
        public void IsActiveView_TwoViewsWithNoFocusAndNoPointer_TheFirstAttachedViewIsActive()
        {
            var scene = CreateScene();

            (window, var first, var second) = TreeTestScreen.ShowTwoViews(scene.Tree);

            Assert.True(first.IsActiveView);
            Assert.False(second.IsActiveView);
        }

        // Two views of the tree side by side. Each view has its own height.
        private (PanelProjectTree First, PanelProjectTree Second) Show(Scene scene, double firstHeight = 600, double secondHeight = 600)
        {
            (window, var first, var second) = TreeTestScreen.ShowTwoViews(scene.Tree, firstHeight, secondHeight);
            return (first, second);
        }

        private static PanelProjectTree Pick(PanelProjectTree first, PanelProjectTree second, int index) => index == 0 ? first : second;

        // The focus goes to an entry of the view, so the view is the active view.
        private void FocusView(PanelProjectTree view, TreeNode node)
        {
            Assert.True(view.Entries.EntryOf(node)!.Focus(NavigationMethod.Tab));
            Dispatcher.UIThread.RunJobs();
            Assert.True(view.IsActiveView);
        }

        private static TextBoxEditable NameBoxOf(PanelProjectTree view, TreeNode node) =>
            view.Entries.EntryOf(node)!.GetVisualDescendants().OfType<TextBoxEditable>().First();

        [AvaloniaTheory]
        [InlineData(0)]
        [InlineData(1)]
        public void IsActiveView_TwoViews_OnlyTheFocusedViewIsActive(int active)
        {
            var scene = CreateScene();
            var (first, second) = Show(scene);

            FocusView(Pick(first, second, active), scene.NodeA);

            Assert.False(Pick(first, second, 1 - active).IsActiveView);
        }

        [AvaloniaTheory]
        [InlineData(0)]
        [InlineData(1)]
        public void AddRequested_TwoViews_OpensTheOnePanelOfTheWindowOnTheActiveView(int active)
        {
            var scene = CreateScene();
            var (first, second) = Show(scene);
            FocusView(Pick(first, second, active), scene.NodeA);

            scene.Tree.AddAtTargetCommand.Execute(null);
            TreeTestScreen.Settle(window!);

            var panel = Pick(first, second, active).MenuAddPanel;
            Assert.Same(panel, Pick(first, second, 1 - active).MenuAddPanel);
            Assert.True(panel.IsOpen);
            Assert.Same(Pick(first, second, active).Scroller, panel.Target);
            panel.Close();
        }

        [AvaloniaTheory]
        [InlineData(0)]
        [InlineData(1)]
        public void MenuRequested_TwoViews_OpensTheMenuOfTheActiveViewOnly(int active)
        {
            var scene = CreateScene();
            var (first, second) = Show(scene);
            scene.Tree.SelectedNode = scene.NodeA;
            TreeTestScreen.Settle(window!);
            FocusView(Pick(first, second, active), scene.NodeA);

            scene.Tree.OpenMenuAtTargetCommand.Execute(null);
            TreeTestScreen.Settle(window!);

            var menu = Pick(first, second, active).Menu;
            Assert.True(menu?.IsOpen);
            Assert.NotEqual(true, Pick(first, second, 1 - active).Menu?.IsOpen);
            menu!.Close();
        }

        [AvaloniaTheory]
        [InlineData(0)]
        [InlineData(1)]
        public void RenameRequested_TwoViews_EditsTheEntryOfTheActiveViewOnly(int active)
        {
            var scene = CreateScene();
            var (first, second) = Show(scene);
            scene.Tree.SelectedNode = scene.NodeA;
            TreeTestScreen.Settle(window!);
            FocusView(Pick(first, second, active), scene.NodeA);

            scene.Tree.RenameSelectedCommand.Execute(null);
            TreeTestScreen.Settle(window!);

            Assert.True(NameBoxOf(Pick(first, second, active), scene.NodeA).IsEditing);
            Assert.False(NameBoxOf(Pick(first, second, 1 - active), scene.NodeA).IsEditing);
        }

        // No view has the focus and the pointer is over no view, so the first view is the active view.
        [AvaloniaFact]
        public void TreeFocusRequested_TwoViewsAndNoFocus_FocusesTheFirstView()
        {
            var scene = CreateScene();
            var (first, second) = Show(scene);
            Assert.Null(window!.FocusManager!.GetFocusedElement());

            scene.Tree.FocusTree();
            Dispatcher.UIThread.RunJobs();

            Assert.True(first.IsKeyboardFocusWithin);
            Assert.False(second.IsKeyboardFocusWithin);
        }

        // The target entry is out of view in the short first view. A view that answers the request brings the target entry into view, so
        // the first view must not scroll.
        [AvaloniaFact]
        public void CollapseOthersRequested_TwoViews_OnlyTheActiveViewMovesItsEntries()
        {
            var scene = CreateScene([12], s => s.Layer.TextureModifierManager.AddItem(typeof(Echo)));
            for (var i = 1; i < 12; i++)
                scene.LayerOfA(i).TextureModifierManager.AddItem(typeof(Echo));
            foreach (var node in scene.All())
                node.IsExpanded = true;
            var (first, second) = Show(scene, firstHeight: 150, secondHeight: 880);
            var target = scene.All().Last(node => node.Item is Echo);
            scene.Tree.SelectedNode = target;
            TreeTestScreen.Settle(window!);
            var scroller = first.Scroller;
            scroller.Offset = scroller.Offset.WithY(0);
            TreeTestScreen.Settle(window!);
            FocusView(second, scene.NodeA);

            scene.Tree.CollapseOthersCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();
            for (var i = 0; i < 10; i++)
                TreeTestScreen.Settle(window!);

            Assert.False(scene.LayerNodeOfA(0).IsExpanded);
            Assert.Equal(0, scroller.Offset.Y);
        }

        // Both side panels of the main window show the tree. Tree.Search focuses the search box of the panel of the active view.
        [AvaloniaTheory]
        [InlineData(0)]
        [InlineData(1)]
        public void SearchFocusRequested_TreeInBothPanels_FocusesTheBoxOfTheActivePanel(int active)
        {
            var (_, mainWindow, viewModel) = windows.ShowMainWindow();
            window = mainWindow;
            viewModel.Project.CompositionManager.AddItem(typeof(CMiX.Core.Compositing.Composition));
            TestServiceProviderFactory.ShowChoice(viewModel, PanelChoice.Tree, PanelSidePosition.Right);
            TestServiceProviderFactory.Pump();
            var hosts = TestServiceProviderFactory.SidePanelsFromLeftToRight(mainWindow);
            Assert.Equal(2, hosts.Count);
            var view = hosts[active].GetVisualDescendants().OfType<PanelProjectTree>().Single();
            Assert.True(view.Entries.EntryOf(viewModel.ProjectTree.Roots[0])!.Focus(NavigationMethod.Tab));
            Dispatcher.UIThread.RunJobs();

            viewModel.ProjectTree.FocusSearch();
            TestServiceProviderFactory.Pump();

            var focused = mainWindow.FocusManager!.GetFocusedElement() as Visual;
            Assert.NotNull(focused);
            Assert.True(hosts[active].GetVisualDescendants().OfType<TextBoxSearchTree>().Single().IsVisualAncestorOf(focused!));
        }

        // Both side panels of the main window show the tree. The pointer is over the tree of the first panel, and the search box of
        // the second panel has the focus.
        private (Window Window, List<PanelSide> Hosts, Main ViewModel) ShowFocusInSecondTextBoxSearchTree()
        {
            var (_, mainWindow, viewModel) = windows.ShowMainWindow();
            window = mainWindow;
            viewModel.Project.CompositionManager.AddItem(typeof(CMiX.Core.Compositing.Composition));
            TestServiceProviderFactory.ShowChoice(viewModel, PanelChoice.Tree, PanelSidePosition.Right);
            TestServiceProviderFactory.Pump();
            var hosts = TestServiceProviderFactory.SidePanelsFromLeftToRight(mainWindow);
            Assert.Equal(2, hosts.Count);
            var firstView = ViewOf(hosts[0]);
            var entry = firstView.Entries.EntryOf(viewModel.ProjectTree.Roots[0])!;
            mainWindow.MouseMove(entry.TranslatePoint(new Point(entry.Bounds.Width / 2, entry.Bounds.Height / 2), mainWindow)!.Value);
            Dispatcher.UIThread.RunJobs();
            Assert.True(firstView.IsPointerOver);
            BoxOf(hosts[1]).Field.FocusInput();
            Dispatcher.UIThread.RunJobs();
            Assert.True(BoxOf(hosts[1]).IsKeyboardFocusWithin);
            return (mainWindow, hosts, viewModel);
        }

        private static PanelProjectTree ViewOf(PanelSide host) => host.GetVisualDescendants().OfType<PanelProjectTree>().Single();

        private static TextBoxSearchTree BoxOf(PanelSide host) => host.GetVisualDescendants().OfType<TextBoxSearchTree>().Single();

        [AvaloniaFact]
        public void FocusTree_FocusInTheTextBoxSearchTreeOfTheSecondPanel_FocusesTheEntriesOfTheSecondPanelOnly()
        {
            var (_, hosts, viewModel) = ShowFocusInSecondTextBoxSearchTree();

            viewModel.ProjectTree.FocusTree();
            TestServiceProviderFactory.Pump();

            Assert.True(ViewOf(hosts[1]).IsKeyboardFocusWithin);
            Assert.False(ViewOf(hosts[0]).IsKeyboardFocusWithin);
        }

        [AvaloniaFact]
        public void FocusSearch_PointerOverTheFirstTreeAndFocusInTheSecondPanel_FocusesTheSecondTextBoxSearchTree()
        {
            var (_, hosts, viewModel) = ShowFocusInSecondTextBoxSearchTree();

            viewModel.ProjectTree.FocusSearch();
            TestServiceProviderFactory.Pump();

            Assert.True(BoxOf(hosts[1]).IsKeyboardFocusWithin);
            Assert.False(BoxOf(hosts[0]).IsKeyboardFocusWithin);
        }

        [AvaloniaFact]
        public void Unwatch_SecondViewLeaves_TheFocusedViewStillTellsTheTreeHasTheFocus()
        {
            var scene = CreateScene();
            var (first, second) = Show(scene);
            var panel = (Panel)second.Parent!;
            Assert.True(first.Entries.EntryOf(scene.Tree.Roots[0])!.Focus(NavigationMethod.Tab));
            Dispatcher.UIThread.RunJobs();
            Assert.True(scene.Tree.Views.IsTreeFocused());

            panel.Children.Remove(second);
            Dispatcher.UIThread.RunJobs();

            Assert.True(scene.Tree.Views.IsTreeFocused());
        }
    }
}
