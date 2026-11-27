// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Threading;
using Avalonia.Controls.Presenters;
using Avalonia.Media;
using CMiX.UI.Panels;
using Avalonia.Controls.Primitives;
using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.Settings;
using CMiX.UI.Popups;
using Microsoft.Extensions.DependencyInjection;
using static CMiX.Studio.Avalonia.Tests.Support.ListTreeTestScreen;

namespace CMiX.Studio.Avalonia.Tests
{
    // The tree of the project stands in its own column, left of the tabs, and is always visible.
    // The tree has the whole height of that column. The master beat is under the tabs only.
    // The two side panels are SpacingSM apart. The splitter lies in the middle of the gap
    // and shows the same bar as the splitters of the rows (GridSplitterCMiX).
    // The cards stand out from the surface behind them. That surface is the color of the main window.
    // The open window takes the panel keys and shows the notifications.
    public class MainWindowLayoutTests : IDisposable
    {
        [AvaloniaFact]
        public void Show_TheTree_StandsLeftOfTheTabsAtTheirTop()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();

            var tree = window.GetVisualDescendants().OfType<ListTreeProject>().Single();
            var tabs = TestServiceProviderFactory.MainTabControl(window);

            Assert.Same(viewModel.ProjectTree, tree.DataContext);
            Assert.True(tree.IsVisible);
            Assert.True(tree.Bounds.Width > 0);

            var treeLeft = tree.TranslatePoint(new(0, 0), window)!.Value;
            var tabsLeft = tabs.TranslatePoint(new(0, 0), window)!.Value;
            Assert.True(treeLeft.X + tree.Bounds.Width <= tabsLeft.X, "The tree is not left of the tabs.");
            Assert.Equal(tabsLeft.Y, treeLeft.Y);
        }

        [AvaloniaFact]
        public void Show_TheTreeAndTheTabs_HaveTheSameWidth()
        {
            var (_, window, _) = windows.ShowMainWindow();
            var tree = window.GetVisualDescendants().OfType<ListTreeProject>().Single();
            var columns = tree.GetVisualAncestors().OfType<Grid>().First(grid => grid.ColumnDefinitions.Count == 3).ColumnDefinitions;

            Assert.True(columns[0].ActualWidth > 0);
            Assert.Equal(columns[0].ActualWidth, columns[2].ActualWidth);
        }

        [AvaloniaFact]
        public void Show_TheMasterBeat_IsUnderTheTabsOnly()
        {
            var (_, window, _) = windows.ShowMainWindow();
            var tree = window.GetVisualDescendants().OfType<ListTreeProject>().Single();
            var tabs = TestServiceProviderFactory.MainTabControl(window);
            var beat = window.GetVisualDescendants().OfType<PanelMasterBeat>().Single();

            var tabsOrigin = tabs.TranslatePoint(new(0, 0), window)!.Value;
            var beatOrigin = beat.TranslatePoint(new(0, 0), window)!.Value;
            var treeOrigin = tree.TranslatePoint(new(0, 0), window)!.Value;

            // The beat is in the right column: it starts and ends inside the width of the tabs.
            Assert.True(beatOrigin.X >= tabsOrigin.X, "The master beat starts left of the tabs.");
            Assert.True(beatOrigin.X + beat.Bounds.Width <= tabsOrigin.X + tabs.Bounds.Width, "The master beat ends right of the tabs.");

            // It is under the tabs, and the tabs end where it starts.
            Assert.True(beatOrigin.Y >= tabsOrigin.Y + tabs.Bounds.Height - 0.5, "The master beat is not under the tabs.");

            // The tree goes down to the bottom of the box of the beat (the box has a padding of 8 around the beat).
            var beatBox = beat.GetVisualAncestors().OfType<Border>().First();
            var beatBoxBottom = beatBox.TranslatePoint(new(0, beatBox.Bounds.Height), window)!.Value.Y;
            Assert.Equal(beatBoxBottom, treeOrigin.Y + tree.Bounds.Height, 0.5);
            Assert.True(tree.Bounds.Height > tabs.Bounds.Height, "The tree is not higher than the tabs.");
        }

        [AvaloniaFact]
        public void Show_TheTabs_KeepTheirWidthOfBefore()
        {
            var (_, window, _) = windows.ShowMainWindow();

            var tabs = TestServiceProviderFactory.MainTabControl(window);

            Assert.True(tabs.Bounds.Width >= 400, "The tabs are narrower than before.");
        }

        [AvaloniaFact]
        public void Add_ACompositionAndALayer_ShowsThemInTheTree()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            var tree = window.GetVisualDescendants().OfType<ListTreeProject>().Single();
            var before = tree.Rows.RealizedRows.Count();

            viewModel.Project.CompositionManager.AddItem(typeof(Composition));
            var composition = (Composition)viewModel.Project.CompositionManager.SelectedItem;
            composition.LayerManager.AddItem(typeof(Layer));
            TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
            TestServiceProviderFactory.Pump();
            Support.ListTreeTestScreen.Settle(window);

            // The group Compositions, the composition, its group Layers and the layer. The tree does not show an empty group.
            Assert.Equal(before + 4, tree.Rows.RealizedRows.Count());
        }

        private (Window Window, GridSplitter Splitter, Grid Grid, ListTreeProject Tree, TabControl Tabs) Show()
        {
            var (_, window, _) = windows.ShowMainWindow();
            var tree = window.GetVisualDescendants().OfType<ListTreeProject>().Single();
            var grid = tree.GetVisualAncestors().OfType<Grid>().First(g => g.ColumnDefinitions.Count == 3);
            var splitter = grid.Children.OfType<GridSplitter>().Single();
            return (window, splitter, grid, tree, TestServiceProviderFactory.MainTabControl(window));
        }

        private static double Left(Visual control, Visual root) => control.TranslatePoint(new Point(0, 0), root)!.Value.X;

        private static double Size(string key) => Convert.ToDouble(Application.Current!.FindResource(key));

        [AvaloniaFact]
        public void Show_TheTwoPanels_AreSpacingSMApart()
        {
            var (window, _, grid, _, _) = Show();
            var panels = grid.Children.OfType<PanelSide>().ToList();

            Assert.Equal(Left(panels[1], window), Left(panels[0], window) + panels[0].Bounds.Width + Size("SpacingSM"), 0.5);
        }

        [AvaloniaFact]
        public void Show_TheColumns_FillTheWholeWidth()
        {
            var (_, _, grid, _, _) = Show();

            Assert.Equal(grid.Bounds.Width, grid.ColumnDefinitions.Sum(column => column.ActualWidth), 0.5);
        }

        [AvaloniaFact]
        public void Show_TheSplitter_LiesInTheMiddleOfTheGap()
        {
            var (window, splitter, grid, _, _) = Show();
            var panels = grid.Children.OfType<PanelSide>().ToList();
            var gapMiddle = Left(panels[0], window) + panels[0].Bounds.Width + Size("SpacingSM") / 2;

            Assert.Equal(Size("SplitterSize"), splitter.Bounds.Width);
            Assert.Equal(gapMiddle, Left(splitter, window) + splitter.Bounds.Width / 2, 0.5);
            Assert.Same(GridResizeDirection.Columns.GetType(), splitter.ResizeDirection.GetType());
            Assert.Equal(GridResizeDirection.Columns, splitter.ResizeDirection);
            Assert.Same(Application.Current!.FindResource("GridSplitterCMiX"), splitter.Theme);

            // It is on top: it comes after the two side panels in the grid.
            Assert.All(grid.Children.OfType<PanelSide>(), host => Assert.True(grid.Children.IndexOf(splitter) > grid.Children.IndexOf(host)));
        }

        [AvaloniaFact]
        public void Drag_TheSplitter_MovesTheEdgeByTheDistanceOfTheMouse()
        {
            var (window, splitter, grid, _, _) = Show();
            var before = grid.ColumnDefinitions[0].ActualWidth;
            var start = splitter.TranslatePoint(new Point(splitter.Bounds.Width / 2, 100), window)!.Value;

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(start + new Vector(40, 0), RawInputModifiers.LeftMouseButton);
            window.MouseUp(start + new Vector(40, 0), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.Equal(before + 40, grid.ColumnDefinitions[0].ActualWidth, 1);
            Assert.Equal(grid.Bounds.Width, grid.ColumnDefinitions.Sum(column => column.ActualWidth), 0.5);
        }

        [AvaloniaFact]
        public void Drag_TheSplitter_StopsAtTheLeastWidthOfAPanel()
        {
            var (window, splitter, grid, _, _) = Show();
            var start = splitter.TranslatePoint(new Point(splitter.Bounds.Width / 2, 100), window)!.Value;

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(start + new Vector(-2000, 0), RawInputModifiers.LeftMouseButton);
            window.MouseUp(start + new Vector(-2000, 0), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Assert.Equal(grid.ColumnDefinitions[0].MinWidth, grid.ColumnDefinitions[0].ActualWidth, 0.5);

            var left = splitter.TranslatePoint(new Point(splitter.Bounds.Width / 2, 100), window)!.Value;
            window.MouseDown(left, MouseButton.Left);
            window.MouseMove(left + new Vector(4000, 0), RawInputModifiers.LeftMouseButton);
            window.MouseUp(left + new Vector(4000, 0), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.Equal(grid.ColumnDefinitions[2].MinWidth, grid.ColumnDefinitions[2].ActualWidth, 0.5);
        }

        // The interface settings read from and saved to a file in the temp folder.
        private (Views.MainWindow Window, Grid Grid, StudioSettingsFile File) ShowWithSettingsFile(StudioSettings settings)
        {
            var file = new StudioSettingsFile(temp.PathOf(StudioSettings.FileName));
            file.Save(settings);
            var (_, shown, _) = windows.ShowMainWindow(services => services.AddSingleton(_ =>
            {
                var state = new InterfaceState(file);
                state.Load();
                return state;
            }));
            shown.UpdateLayout();
            return (shown, shown.FindControl<Grid>("gridPanels")!, file);
        }

        private static double LeftShare(Grid grid) =>
            grid.ColumnDefinitions[0].ActualWidth / (grid.ColumnDefinitions[0].ActualWidth + grid.ColumnDefinitions[2].ActualWidth);

        [AvaloniaFact]
        public void Drag_TheSplitter_SavesTheShareOfTheLeftColumn()
        {
            var (shown, grid, file) = ShowWithSettingsFile(new StudioSettings());
            var splitter = shown.FindControl<GridSplitter>("splitterPanels")!;
            var start = splitter.TranslatePoint(new Point(splitter.Bounds.Width / 2, 100), shown)!.Value;

            shown.MouseDown(start, MouseButton.Left);
            shown.MouseMove(start + new Vector(60, 0), RawInputModifiers.LeftMouseButton);
            Assert.Equal(0.5, file.Current.Interface.LeftColumnShare);
            shown.MouseUp(start + new Vector(60, 0), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            shown.UpdateLayout();
            file.SaveCurrent();

            Assert.True(LeftShare(grid) > 0.5, "The drag did not move the edge.");
            Assert.Equal(LeftShare(grid), file.Load().Interface.LeftColumnShare, 3);
        }

        [AvaloniaFact]
        public void Close_TheWindow_WritesTheInterfaceSettings()
        {
            var file = new StudioSettingsFile(temp.PathOf(StudioSettings.FileName));
            // Not through ShowMainWindow: its close removes the folder of the file.
            var provider = TestServiceProviderFactory.Create(services =>
            {
                services.AddSingleton(_ => file);
                services.AddSingleton(_ => new InterfaceState(file));
            });
            var shown = TestServiceProviderFactory.CreateMainWindow(provider);
            shown.Show();
            Dispatcher.UIThread.RunJobs();

            provider.GetRequiredService<InterfaceState>().LeftColumnShare = 0.3;
            shown.Close();

            Assert.Equal(0.3, file.Load().Interface.LeftColumnShare);
        }

        [AvaloniaFact]
        public void Show_ASavedShare_GivesTheLeftColumnThatShareInEveryWindowWidth()
        {
            var (shown, grid, _) = ShowWithSettingsFile(new StudioSettings { Interface = new InterfaceSettings { LeftColumnShare = 0.35 } });

            Assert.Equal(0.35, LeftShare(grid), 2);

            shown.Width = 1400;
            shown.UpdateLayout();

            Assert.Equal(0.35, LeftShare(grid), 2);
        }

        [AvaloniaFact]
        public void Show_ASavedShareOutOfRange_GivesTwoColumnsOfTheSameWidth()
        {
            var (_, grid, _) = ShowWithSettingsFile(new StudioSettings { Interface = new InterfaceSettings { LeftColumnShare = 4 } });

            Assert.Equal(grid.ColumnDefinitions[0].ActualWidth, grid.ColumnDefinitions[2].ActualWidth, 0.5);
        }

        [AvaloniaFact]
        public void Show_TheSplitter_LeavesTheScrollBarOfTheTreeFree()
        {
            var (window, splitter, _, tree, _) = Show();
            var bar = tree.GetVisualDescendants().OfType<global::Avalonia.Controls.Primitives.ScrollBar>().First(b => b.Orientation == global::Avalonia.Layout.Orientation.Vertical);

            var barRight = Left(bar, window) + bar.Bounds.Width;

            Assert.True(barRight <= Left(splitter, window) + 0.5, "The splitter is over the scroll bar of the tree.");
        }

        private static int Brightness(IBrush? brush)
        {
            var color = ((ISolidColorBrush)brush!).Color;
            return color.R + color.G + color.B;
        }

        [AvaloniaFact]
        public void Show_TheWindowSurface_IsDarkerThanTheCards()
        {
            var (_, window, _) = windows.ShowMainWindow();
            var cards = Brightness((IBrush)Application.Current!.FindResource("PanelBackgroundLevel1Brush")!);

            Assert.True(Brightness(window.Background) < cards, "The window is not darker than the cards.");

            var mainPanel = window.GetVisualDescendants().OfType<DockPanel>().First(d => d.Background != null);
            Assert.True(Brightness(mainPanel.Background) < cards, "The main panel is not darker than the cards.");
        }

        // Where the card of a ModelEntity is shown: the Entities tab, and the entity tab of a layer.
        [AvaloniaTheory]
        [InlineData("TabEntities")]
        [InlineData("TabLayers")]
        public void Show_NothingBehindTheCards_IsLighterThanTheSidePanel(string tabName)
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            viewModel.EntityManager.AddItem(typeof(Entity));
            viewModel.Project.CompositionManager.AddItem(typeof(Composition));
            var composition = (Composition)viewModel.Project.CompositionManager.SelectedItem;
            composition.LayerManager.AddItem(typeof(Layer));
            ((Layer)composition.LayerManager.SelectedItem).ModelEntityManager.AddItem(typeof(Entity));
            var tabs = TestServiceProviderFactory.MainTabControl(window);
            tabs.SelectedItem = tabs.Items.OfType<TabItem>().First(t => t.Content?.GetType().Name == tabName);
            TestServiceProviderFactory.Pump();

            var card = window.GetVisualDescendants().OfType<ExpanderIndented>().First();
            var sidePanel = Brightness((IBrush)Application.Current!.FindResource("PanelSideBackgroundBrush")!);

            foreach (var ancestor in card.GetVisualAncestors())
            {
                var brush = ancestor switch
                {
                    Border border => border.Background,
                    Panel panel => panel.Background,
                    ContentPresenter presenter => presenter.Background,
                    _ => null,
                } as ISolidColorBrush;

                if (brush != null && brush.Color.A > 0)
                    Assert.True(Brightness(brush) <= sidePanel, $"{ancestor.GetType().Name} {(ancestor as Control)?.Name} paints a color lighter than the side panel behind the cards.");
            }
        }

        // The tabs of a layer (entity, camera, light, ...) sit on a strip lighter than the window.
        // The strip runs down the whole height, also under the last tab.
        [AvaloniaFact]
        public void Show_TheTabStripOfALayer_IsLighterThanTheWindowAndFillsTheHeight()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            viewModel.Project.CompositionManager.AddItem(typeof(Composition));
            var composition = (Composition)viewModel.Project.CompositionManager.SelectedItem;
            composition.LayerManager.AddItem(typeof(Layer));
            var mainTabs = TestServiceProviderFactory.MainTabControl(window);
            mainTabs.SelectedItem = mainTabs.Items.OfType<TabItem>().First(t => t.Content?.GetType().Name == "TabLayers");
            TestServiceProviderFactory.Pump();

            var layerTabs = window.GetVisualDescendants().OfType<Views.Layer>().First().GetVisualDescendants().OfType<TabControl>().First();
            var strip = layerTabs.GetVisualDescendants().OfType<Border>().First(b => b.Child is ItemsPresenter);

            Assert.True(Brightness(strip.Background) > Brightness(window.Background), "The tab strip is not lighter than the window.");
            Assert.Equal(layerTabs.Bounds.Height, strip.Bounds.Height);
        }

        // Every tab sits on the surface of the main window. The network tab had a lighter surface of its own.
        [AvaloniaTheory]
        [InlineData("Network", "PanelSync")]
        public void Show_TheNetworkTab_SitsOnTheSurfaceOfTheWindow(string icon, string viewName)
        {
            var (_, window, _) = windows.ShowMainWindow();
            var tabs = TestServiceProviderFactory.MainTabControl(window);
            tabs.SelectedItem = tabs.Items.OfType<TabItem>().First(tab => tab.Header is CMiX.UI.Controls.AppIcon appIcon && appIcon.IconKey == icon);
            TestServiceProviderFactory.Pump();

            var view = window.GetVisualDescendants().OfType<UserControl>().First(control => control.GetType().Name == viewName);
            var surfaces = new List<IBrush?> { view.Background };
            surfaces.AddRange(view.GetVisualDescendants().OfType<Border>().Where(border => border.Name == "dropBorder").Select(border => border.Background));
            var windowBrightness = Brightness(window.Background);

            foreach (var brush in surfaces.OfType<ISolidColorBrush>().Where(brush => brush.Color.A > 0))
                Assert.True(Brightness(brush) <= windowBrightness, $"{viewName} paints a color lighter than the window.");
        }

        // The assets are a panel of a side now. They sit on the surface of the window too.
        [AvaloniaFact]
        public void Show_TheAssetsPanel_SitsOnTheSurfaceOfTheWindow()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            viewModel.RightPanel = CMiX.Studio.Avalonia.ViewModels.PanelChoice.Assets;
            TestServiceProviderFactory.Pump();

            var view = window.GetVisualDescendants().OfType<UserControl>().First(control => control.GetType().Name == "AssetManager");
            var surfaces = new List<IBrush?> { view.Background };
            surfaces.AddRange(view.GetVisualDescendants().OfType<Border>().Where(border => border.Name == "dropBorder").Select(border => border.Background));
            var windowBrightness = Brightness(window.Background);

            foreach (var brush in surfaces.OfType<ISolidColorBrush>().Where(brush => brush.Color.A > 0))
                Assert.True(Brightness(brush) <= windowBrightness, "AssetManager paints a color lighter than the window.");
        }

        private Views.MainWindow? window;
        private readonly TestWindows windows = new();
        private readonly TempFolder temp = new("panellayout");

        public void Dispose()
        {
            windows.Dispose();
            Dispatcher.UIThread.RunJobs();
            temp.Dispose();
        }

        [AvaloniaFact]
        public void Show_TheMainWindow_AttachesThePanelFocusAndTheNotification()
        {
            var (provider, shown, viewModel) = windows.ShowMainWindow();
            window = shown;
            viewModel.Project.CompositionManager.AddItem(typeof(Composition));
            var composition = (Composition)viewModel.Project.CompositionManager.ManagerData.Items[0];
            composition.LayerManager.AddItem(typeof(Layer));
            TestServiceProviderFactory.Pump();
            TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
            TestServiceProviderFactory.Pump();
            var layerNode = viewModel.ProjectTree.CompositionNodes()[0].Children[0].Children[0];
            viewModel.ProjectTree.SelectedNode = layerNode;
            Settle(window);
            var sides = window.GetVisualDescendants().OfType<PanelSide>()
                .OrderBy(side => side.TranslatePoint(default, window)!.Value.X).ToList();
            var layerItem = sides[0].GetVisualDescendants().OfType<ListTreeProject>().Single().Rows.RowOf(layerNode)!;
            layerItem.Focus();
            Settle(window);
            sides[1].FindControl<ComboBox>("picker")!.Focus();
            Settle(window);

            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Settle(window);
            provider.GetRequiredService<StatusNotice>().Show("Opened");

            Assert.Same(layerItem, window.FocusManager!.GetFocusedElement());
            Assert.Equal("Opened", window.FindControl<PanelNotification>("panelNotification")!.Notification.Text);
        }
    }
}
