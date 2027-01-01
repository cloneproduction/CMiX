// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Entities;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Tempo;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Areas;
using CMiX.UI.Areas.Tree;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeTestScreen;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Windows;

// The tree of the project stands in its own column, left of the tabs, and is always visible.
// The tree has the whole height of that column. The master beat is under the tabs only.
// The two side panels are SpacingMD apart. The splitter lies in the middle of the gap
// and shows the same bar as the splitters of the rows (the theme of the type GridSplitter).
// The cards stand out from the surface behind them. That surface is the color of the main window.
// The open window takes the panel keys.
public class MainWindowLayoutTests : IDisposable
{
    // A drag leaves one pixel of an area.
    private const double LeastWidth = 1;

    [AvaloniaFact]
    public void Show_TheTree_StandsLeftOfTheTabsAtTheirTop()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();

        var tree = window.GetVisualDescendants().OfType<PanelProjectTree>().Single();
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
        var sides = new SidePanels(window);

        Assert.True(sides.Left.Width > 0);
        Assert.Equal(sides.Left.Width, sides.Right.Width, 1);
    }

    [AvaloniaFact]
    public void Show_TheTempoStrip_IsAboveBothSidePanels()
    {
        var (_, window, _) = windows.ShowMainWindow();
        var tree = window.GetVisualDescendants().OfType<PanelProjectTree>().Single();
        var strip = window.GetVisualDescendants().OfType<PanelTempo>().Single();

        var stripBottom = strip.TranslatePoint(new(0, strip.Bounds.Height), window)!.Value.Y;

        Assert.True(stripBottom <= tree.TranslatePoint(new(0, 0), window)!.Value.Y, "The tempo strip is not above the panels.");
        Assert.True(strip.Bounds.Width > tree.Bounds.Width, "The tempo strip is not wider than one panel.");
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
        var tree = window.GetVisualDescendants().OfType<PanelProjectTree>().Single();
        var before = tree.Entries.Controls.RealizedEntries.Count();

        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)viewModel.Project.CompositionManager.SelectedItem;
        composition.LayerManager.Edits.AddItem(typeof(Layer));
        TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
        TestServiceProviderFactory.Pump();
        Support.TreeTestScreen.Settle(window);

        // The composition and the layer.
        Assert.Equal(before + 2, tree.Entries.Controls.RealizedEntries.Count());
    }

    private (Window Window, GridSplitter Splitter, SidePanels Sides, PanelProjectTree Tree, TabControl Tabs) Show()
    {
        var (_, window, _) = windows.ShowMainWindow();
        var tree = window.GetVisualDescendants().OfType<PanelProjectTree>().Single();
        var sides = new SidePanels(window);
        return (window, sides.Edge, sides, tree, TestServiceProviderFactory.MainTabControl(window));
    }

    private static double Left(Visual control, Visual root) => control.TranslatePoint(new Point(0, 0), root)!.Value.X;

    // The split of the two side panels, under the Tempo area of the default tree.
    private sealed class SidePanels
    {
        private readonly AreaSplit split;

        public SidePanels(Window window)
        {
            Areas = window.FindControl<PanelAreas>("panelAreas")!;
            split = (AreaSplit)((AreaSplit)Areas.Tree!.Root).Second;
        }

        public PanelAreas Areas { get; }

        public GridSplitterEdge Edge => Areas.EdgeOf(split)!;

        public Rect Left => Areas.HostOf((AreaLeaf)split.First)!.Bounds;

        public Rect Right => Areas.HostOf((AreaLeaf)split.Second)!.Bounds;

        public double LeftShare => Left.Width / (Left.Width + Right.Width);
    }

    // The PanelSide of each area of the split of the side panels, from left to right.
    private static List<PanelSide> PanelsOf(SidePanels sides) =>
        sides.Areas.GetVisualDescendants().OfType<PanelSide>()
            .Where(panel => panel.Choice != CMiX.Studio.Avalonia.Shell.Areas.PanelChoice.Tempo).OrderBy(panel => Left(panel, sides.Areas)).ToList();

    private static double Size(string key) => Convert.ToDouble(Application.Current!.FindResource(key));

    [AvaloniaFact]
    public void Show_TheDefaultTree_ShowsAPanelSideInTheHostOfEachArea()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var areas = window.FindControl<PanelAreas>("panelAreas")!;
        var leaves = viewModel.Areas.Leaves();

        Assert.Same(viewModel.Areas, areas.Tree);
        Assert.Equal(3, leaves.Count);
        Assert.All(leaves, leaf =>
        {
            var panel = Assert.IsType<PanelSide>(areas.HostOf(leaf)!.Child);
            Assert.Same(viewModel, panel.Context);
            Assert.Same(CMiX.Studio.Avalonia.Shell.Areas.PanelChoice.All, panel.Choices);
            Assert.Equal(leaf.Key, panel.Choice!.Key);
        });
    }

    // The area shows the Tree with the context of the window, and the tree view has the tree of the project.
    private static void AssertShowsTheTree(PanelAreas areas, AreaLeaf leaf, CMiX.Studio.Avalonia.Shell.Windows.Main viewModel)
    {
        var panel = Assert.IsType<PanelSide>(areas.HostOf(leaf)!.Child);
        Assert.Same(viewModel, panel.Context);
        Assert.Same(CMiX.Studio.Avalonia.Shell.Areas.PanelChoice.All, panel.Choices);
        Assert.Same(CMiX.Studio.Avalonia.Shell.Areas.PanelChoice.Tree, panel.Choice);
        Assert.Equal(CMiX.Studio.Avalonia.Shell.Areas.PanelChoice.Tree.Key, leaf.Key);
        var tree = panel.GetVisualDescendants().OfType<PanelProjectTree>().Single();
        Assert.Same(viewModel.ProjectTree, tree.DataContext);
    }

    [AvaloniaFact]
    public void SplitArea_TheTreeArea_ShowsTheTreeWithItsContextInBothAreas()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var areas = window.FindControl<PanelAreas>("panelAreas")!;
        var first = viewModel.Areas.Leaves()[1];
        Assert.Equal(CMiX.Studio.Avalonia.Shell.Areas.PanelChoice.Tree.Key, first.Key);

        var split = viewModel.Areas.SplitArea(first, SplitDirection.Horizontal);
        TestServiceProviderFactory.Pump();

        AssertShowsTheTree(areas, first, viewModel);
        AssertShowsTheTree(areas, (AreaLeaf)split.Second, viewModel);
    }

    [AvaloniaFact]
    public void JoinArea_TheSplitOfTheTreeArea_KeepsTheTreeWithItsContext()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var areas = window.FindControl<PanelAreas>("panelAreas")!;
        var first = viewModel.Areas.Leaves()[1];
        var split = viewModel.Areas.SplitArea(first, SplitDirection.Horizontal);
        TestServiceProviderFactory.Pump();

        viewModel.Areas.JoinArea(split, AreaSide.First);
        TestServiceProviderFactory.Pump();

        AssertShowsTheTree(areas, first, viewModel);
    }

    [AvaloniaFact]
    public void Show_TheTwoPanels_AreSpacingMDApart()
    {
        var (window, _, sides, _, _) = Show();
        var panels = PanelsOf(sides);

        Assert.Equal(Left(panels[1], window), Left(panels[0], window) + panels[0].Bounds.Width + Size("SpacingMD"), 0.5);
    }

    private static void AssertFillTheWholeWidth(SidePanels sides)
    {
        Assert.Equal(0, sides.Left.X);
        Assert.Equal(sides.Left.Right, sides.Edge.Bounds.X, 0.5);
        Assert.Equal(sides.Edge.Bounds.Right, sides.Right.X, 0.5);
        Assert.Equal(sides.Areas.Bounds.Width, sides.Right.Right, 0.5);
    }

    [AvaloniaFact]
    public void Show_TheColumns_FillTheWholeWidth()
    {
        var (_, _, sides, _, _) = Show();

        AssertFillTheWholeWidth(sides);
    }

    [AvaloniaFact]
    public void Show_TheSplitter_LiesInTheMiddleOfTheGap()
    {
        var (window, splitter, sides, _, _) = Show();
        var panels = PanelsOf(sides);
        var gapMiddle = Left(panels[0], window) + panels[0].Bounds.Width + Size("SpacingMD") / 2;

        Assert.Equal(Size("SplitterSize"), splitter.Bounds.Width);
        Assert.Equal(gapMiddle, Left(splitter, window) + splitter.Bounds.Width / 2, 0.5);
        Assert.Same(GridResizeDirection.Columns.GetType(), splitter.ResizeDirection.GetType());
        Assert.Equal(GridResizeDirection.Columns, splitter.ResizeDirection);
        Assert.Same(Application.Current!.FindResource(typeof(GridSplitter)), splitter.Theme);

        // It is on top: it comes after the hosts of the two areas.
        var children = sides.Areas.Children;
        Assert.All(panels, panel => Assert.True(children.IndexOf((Control)panel.Parent!) < children.IndexOf(splitter)));
    }

    [AvaloniaFact]
    public void Drag_TheSplitter_MovesTheEdgeByTheDistanceOfTheMouse()
    {
        var (window, splitter, sides, _, _) = Show();
        var before = sides.Left.Width;
        var start = splitter.TranslatePoint(new Point(splitter.Bounds.Width / 2, 100), window)!.Value;

        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(start + new Vector(40, 0), RawInputModifiers.LeftMouseButton);
        window.MouseUp(start + new Vector(40, 0), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        Assert.Equal(before + 40, sides.Left.Width, 1);
        AssertFillTheWholeWidth(sides);
    }

    [AvaloniaFact]
    public void Drag_TheSplitter_StopsAtTheLeastWidthOfAPanel()
    {
        var (window, splitter, sides, _, _) = Show();
        var start = splitter.TranslatePoint(new Point(splitter.Bounds.Width / 2, 100), window)!.Value;

        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(start + new Vector(-2000, 0), RawInputModifiers.LeftMouseButton);
        window.MouseUp(start + new Vector(-2000, 0), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Assert.Equal(LeastWidth, sides.Left.Width, 0.5);

        var left = splitter.TranslatePoint(new Point(splitter.Bounds.Width / 2, 100), window)!.Value;
        window.MouseDown(left, MouseButton.Left);
        window.MouseMove(left + new Vector(4000, 0), RawInputModifiers.LeftMouseButton);
        window.MouseUp(left + new Vector(4000, 0), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        Assert.Equal(LeastWidth, sides.Right.Width, 0.5);
    }

    // The interface settings read from and saved to a file in the temp folder.
    private (CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow Window, SidePanels Sides, SettingsFile<StateSettings> File) ShowWithSettingsFile(StateSettings settings)
    {
        var file = new SettingsFile<StateSettings>(temp.PathOf(StateSettings.FileName));
        file.Save(settings);
        var preferences = new SettingsFile<PreferencesSettings>(temp.PathOf(PreferencesSettings.FileName));
        var (_, shown, _) = windows.ShowMainWindow(services => services.AddSingleton(_ =>
        {
            var state = new InterfaceState(preferences, file);
            state.Load();
            return state;
        }));
        shown.UpdateLayout();
        return (shown, new SidePanels(shown), file);
    }

    [AvaloniaFact]
    public void Drag_TheEdge_WritesTheAreasInTheFile()
    {
        var (shown, sides, file) = ShowWithSettingsFile(new StateSettings());
        var splitter = sides.Edge;
        var start = splitter.TranslatePoint(new Point(splitter.Bounds.Width / 2, 100), shown)!.Value;

        shown.MouseDown(start, MouseButton.Left);
        shown.MouseMove(start + new Vector(60, 0), RawInputModifiers.LeftMouseButton);
        Assert.True(file.Current.Areas!.Second!.Ratio > 0.5, "The settings do not follow the drag.");
        Assert.Null(new SettingsFile<StateSettings>(temp.PathOf(StateSettings.FileName)).Load().Areas);
        shown.MouseUp(start + new Vector(60, 0), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        shown.UpdateLayout();
        file.SaveCurrent();

        var saved = file.Load();
        Assert.True(sides.LeftShare > 0.5, "The drag did not move the edge.");
        Assert.Equal(sides.LeftShare, saved.Areas!.Second!.Ratio, 3);
    }

    [AvaloniaFact]
    public void Show_WithTheDefaultSettings_ChangesNoSetting() => AssertShowChangesNoSetting(new PreferencesSettings(), new StateSettings());

    [AvaloniaFact]
    public void Show_WithSavedSettings_ChangesNoSetting() => AssertShowChangesNoSetting(
        new PreferencesSettings
        {
            Interface = new InterfaceSettings { ShowKeyHints = false, Language = "en" },
            AutoSave = new AutoSaveSettings { Minutes = 7 }
        },
        new StateSettings
        {
            EngineListCount = 3,
            Areas = AreaSettings.From(new AreaSplit(SplitDirection.Horizontal, 0.3, new AreaLeaf("Tree"), new AreaLeaf("Tabs")))
        });

    private void AssertShowChangesNoSetting(PreferencesSettings preferencesSettings, StateSettings settings)
    {
        var connection = new SettingsFile<ConnectionSettings>(temp.PathOf(ConnectionSettings.FileName));
        connection.Save(new ConnectionSettings { Redis = new RedisSettings { PeerName = "Desk" } });
        var connectionBefore = JsonSettingsFile.Serialize(connection.Current);
        var preferences = new SettingsFile<PreferencesSettings>(temp.PathOf(PreferencesSettings.FileName));
        preferences.Save(preferencesSettings);
        var file = new SettingsFile<StateSettings>(temp.PathOf(StateSettings.FileName));
        file.Save(settings);
        var preferencesBefore = JsonSettingsFile.Serialize(preferences.Current);
        var before = JsonSettingsFile.Serialize(file.Current);
        // The load raises Changed for each value that is not the default, so the count starts after it.
        var state = new InterfaceState(preferences, file);
        state.Load();
        var autoSave = new AutoSaveState(preferences);
        autoSave.Load();
        var changes = 0;
        connection.Changed += (_, _) => changes++;
        preferences.Changed += (_, _) => changes++;
        file.Changed += (_, _) => changes++;

        var (_, shown, _) = windows.ShowMainWindow(services =>
        {
            services.AddSingleton(_ => connection);
            services.AddSingleton(_ => preferences);
            services.AddSingleton(_ => file);
            services.AddSingleton(_ => state);
            services.AddSingleton(_ => autoSave);
        });
        shown.UpdateLayout();
        TestServiceProviderFactory.Pump();

        Assert.Equal(0, changes);
        Assert.Equal(connectionBefore, JsonSettingsFile.Serialize(connection.Current));
        Assert.Equal(preferencesBefore, JsonSettingsFile.Serialize(preferences.Current));
        Assert.Equal(before, JsonSettingsFile.Serialize(file.Current));
    }

    [AvaloniaFact]
    public void Close_TheWindow_WritesTheInterfaceSettings()
    {
        var preferences = new SettingsFile<PreferencesSettings>(temp.PathOf(PreferencesSettings.FileName));
        var file = new SettingsFile<StateSettings>(temp.PathOf(StateSettings.FileName));
        // Not through ShowMainWindow: its close removes the folder of the file.
        var provider = TestServiceProviderFactory.Create(services =>
        {
            services.AddSingleton(_ => preferences);
            services.AddSingleton(_ => file);
            services.AddSingleton(_ =>
            {
                var state = new InterfaceState(preferences, file);
                state.Load();
                return state;
            });
        });
        var shown = TestServiceProviderFactory.CreateMainWindow(provider);
        shown.Show();
        Dispatcher.UIThread.RunJobs();

        var interfaceState = provider.GetRequiredService<InterfaceState>();
        ((AreaSplit)interfaceState.Areas.Root).Ratio = 0.3;
        interfaceState.ShowKeyHints = false;
        shown.Close();

        Assert.Equal(0.3, file.Load().Areas!.Ratio);
        Assert.False(preferences.Load().Interface.ShowKeyHints);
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
        var cards = Brightness((IBrush)Application.Current!.FindResource("SurfacePanelBrush")!);

        Assert.True(Brightness(window.Background) < cards, "The window is not darker than the cards.");

        var mainPanel = window.GetVisualDescendants().OfType<DockPanel>().First(d => d.Background is not null);
        Assert.True(Brightness(mainPanel.Background) < cards, "The main panel is not darker than the cards.");
    }

    // The card of a PanelEntity in the Entities tab.
    [AvaloniaFact]
    public void Show_NothingBehindTheCards_IsLighterThanTheSidePanel()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        viewModel.EntityManager.Edits.AddItem(typeof(Entity));
        TestServiceProviderFactory.SelectMainTab(window, "Geometry");

        var card = window.GetVisualDescendants().OfType<ExpanderIndented>().First();
        var sidePanel = Brightness((IBrush)Application.Current!.FindResource("SurfaceSideBrush")!);

        foreach (var ancestor in card.GetVisualAncestors())
        {
            var brush = ancestor switch
            {
                Border border => border.Background,
                Panel panel => panel.Background,
                ContentPresenter presenter => presenter.Background,
                _ => null,
            } as ISolidColorBrush;

            if (brush is not null && brush.Color.A > 0)
                Assert.True(Brightness(brush) <= sidePanel, $"{ancestor.GetType().Name} {(ancestor as Control)?.Name} paints a color lighter than the side panel behind the cards.");
        }
    }

    // The network panel sits on the surface of the main window. It had a lighter surface of its own.
    [AvaloniaFact]
    public void Show_TheNetworkPanel_SitsOnTheSurfaceOfTheWindow()
    {
        const string viewName = "PanelNetwork";
        var (_, window, viewModel) = windows.ShowMainWindow();
        TestServiceProviderFactory.ShowChoice(viewModel, CMiX.Studio.Avalonia.Shell.Areas.PanelChoice.Network, PanelSidePosition.Right);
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
        TestServiceProviderFactory.ShowChoice(viewModel, CMiX.Studio.Avalonia.Shell.Areas.PanelChoice.Assets, PanelSidePosition.Right);
        TestServiceProviderFactory.Pump();

        var view = window.GetVisualDescendants().OfType<UserControl>().First(control => control.GetType().Name == "AssetManager");
        var surfaces = new List<IBrush?> { view.Background };
        surfaces.AddRange(view.GetVisualDescendants().OfType<Border>().Where(border => border.Name == "dropBorder").Select(border => border.Background));
        var windowBrightness = Brightness(window.Background);

        foreach (var brush in surfaces.OfType<ISolidColorBrush>().Where(brush => brush.Color.A > 0))
            Assert.True(Brightness(brush) <= windowBrightness, "AssetManager paints a color lighter than the window.");
    }

    private CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow? window;
    private readonly TestWindows windows = new();
    private readonly TempFolder temp = TempFolder.Create("panellayout");

    public void Dispose()
    {
        windows.Dispose();
        Dispatcher.UIThread.RunJobs();
        temp.Dispose();
    }

    [AvaloniaFact]
    public void Show_TheMainWindow_AttachesThePanelFocus()
    {
        var (_, shown, viewModel) = windows.ShowMainWindow();
        window = shown;
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)viewModel.Project.CompositionManager.ManagerData.Items[0];
        composition.LayerManager.Edits.AddItem(typeof(Layer));
        TestServiceProviderFactory.Pump();
        TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
        TestServiceProviderFactory.Pump();
        var layerNode = viewModel.ProjectTree.CompositionNodes()[0].Children[0];
        viewModel.ProjectTree.Selection.SelectedNode = layerNode;
        Settle(window);
        var sides = TestServiceProviderFactory.SidePanelsFromLeftToRight(window);
        var layerItem = sides[0].GetVisualDescendants().OfType<PanelProjectTree>().Single().Entries.EntryOf(layerNode)!;
        layerItem.Focus();
        Settle(window);
        sides[1].FindControl<ComboBox>("picker")!.Focus();
        Settle(window);

        window.MouseMove(sides[0].TranslatePoint(new Point(sides[0].Bounds.Width / 2, sides[0].Bounds.Height / 2), window)!.Value);
        Settle(window);

        Assert.Same(layerItem, window.FocusManager!.GetFocusedElement());
    }
    // A drag of the edge far up, then layout passes as the pointer moves in the Studio.
    private static void DragUp(CMiX.Studio.Avalonia.Views.Shell.Windows.MainWindow window, GridSplitterEdge edge)
    {
        var start = edge.TranslatePoint(new Point(edge.Bounds.Width / 2, edge.Bounds.Height / 2), window)!.Value;
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(start + new Vector(0, -2000), RawInputModifiers.LeftMouseButton);
        window.MouseUp(start + new Vector(0, -2000), MouseButton.Left);
        for (var pass = 0; pass < 5; pass++)
        {
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }
    }

    // The area keeps its bar and the outline around it, and the picker is whole inside the area.
    private static void AssertStopsAtTheBar(PanelAreas areas, AreaLeaf leaf)
    {
        var host = areas.HostOf(leaf)!;
        var panel = (PanelSide)host.Child!;
        var least = AreaLeastHeight.GetValue(panel);
        var picker = panel.FindControl<ComboBox>("picker")!;
        var pickerTop = picker.TranslatePoint(new Point(0, 0), host)!.Value.Y;

        Assert.True(least > 0, $"The least height is {least}.");
        Assert.Equal(least, host.Bounds.Height, 0.5);
        Assert.True(pickerTop >= 0 && pickerTop + picker.Bounds.Height <= host.Bounds.Height + 0.5, $"The picker is at {pickerTop}, {picker.Bounds.Height} high, in an area {host.Bounds.Height} high.");
    }

    [AvaloniaFact]
    public void Drag_TheEdgeUnderTheTempoAreaUp_StopsAtTheBarOfTheTempoArea()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var areas = window.FindControl<PanelAreas>("panelAreas")!;
        var root = (AreaSplit)viewModel.Areas.Root;
        var edge = areas.EdgeOf(root)!;

        DragUp(window, edge);

        AssertStopsAtTheBar(areas, (AreaLeaf)root.First);
    }

    // The split comes from the split mode, as in the Studio: a split entry, then a click in the area.
    [AvaloniaFact]
    public void Drag_TheEdgeOfANewStackedSplitUp_StopsAtTheBarOfTheUpperArea()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var areas = window.FindControl<PanelAreas>("panelAreas")!;
        var leaf = viewModel.Areas.Leaves()[1];
        leaf.Key = CMiX.Studio.Avalonia.Shell.Areas.PanelChoice.Tabs.Key;
        TestServiceProviderFactory.Pump();
        var host = areas.HostOf(leaf)!;
        var center = host.TranslatePoint(new Point(host.Bounds.Width / 2, host.Bounds.Height / 2), window)!.Value;
        window.MouseMove(center);
        TestServiceProviderFactory.Pump();
        areas.StartSplit(leaf, SplitDirection.Vertical);
        TestServiceProviderFactory.Pump();
        window.MouseMove(center);
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        TestServiceProviderFactory.Pump();
        window.UpdateLayout();
        var split = Assert.IsType<AreaSplit>(((AreaSplit)((AreaSplit)viewModel.Areas.Root).Second).First);
        var edge = areas.EdgeOf(split)!;

        DragUp(window, edge);

        Assert.Same(leaf, split.First);
        AssertStopsAtTheBar(areas, leaf);
    }
}
