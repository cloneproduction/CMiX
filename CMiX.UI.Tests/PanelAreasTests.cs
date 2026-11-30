// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Areas;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // The view of a tree of areas: the bounds follow the ratios, and a change of the tree keeps the hosts of the leaves that stay.
    public class PanelAreasTests
    {
        private const double WindowWidth = 900;
        private const double WindowHeight = 600;
        private const double Tolerance = 1;

        private sealed class ThreeAreas
        {
            public AreaLeaf Tree { get; } = new("Tree");
            public AreaLeaf Inspector { get; } = new("Inspector");
            public AreaLeaf Tabs { get; } = new("Tabs");
            public AreaTree Areas { get; }
            public PanelAreas Panel { get; } = new();

            public ThreeAreas(double treeRatio)
            {
                Areas = new AreaTree(new AreaSplit(SplitDirection.Horizontal, treeRatio, Tree,
                    new AreaSplit(SplitDirection.Vertical, 0.6, Inspector, Tabs)));
            }
        }

        private static ThreeAreas Show(double treeRatio)
        {
            var areas = new ThreeAreas(treeRatio);
            areas.Panel.Tree = areas.Areas;
            TestWindow.Show(areas.Panel, WindowWidth, WindowHeight);
            return areas;
        }

        private static Border Host(ThreeAreas areas, AreaLeaf leaf) => Assert.IsType<Border>(areas.Panel.HostOf(leaf));

        private static void Settle()
        {
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Show_ThreeAreas_TheBoundsFollowTheRatios()
        {
            var areas = Show(0.3);
            var width = areas.Panel.Bounds.Width;
            var height = areas.Panel.Bounds.Height;

            var tree = Host(areas, areas.Tree).Bounds;
            var inspector = Host(areas, areas.Inspector).Bounds;
            var tabs = Host(areas, areas.Tabs).Bounds;

            Assert.Equal(width * 0.3, tree.Width, Tolerance);
            Assert.Equal(height, tree.Height, Tolerance);
            Assert.Equal(width * 0.7, inspector.Width, Tolerance);
            Assert.Equal(height * 0.6, inspector.Height, Tolerance);
            Assert.Equal(width * 0.7, tabs.Width, Tolerance);
            Assert.Equal(height * 0.4, tabs.Height, Tolerance);
        }

        [AvaloniaFact]
        public void Ratio_Changed_TheBoundsFollow()
        {
            var areas = Show(0.3);
            var split = Assert.IsType<AreaSplit>(areas.Areas.Root);

            split.Ratio = 0.5;
            Settle();

            Assert.Equal(areas.Panel.Bounds.Width * 0.5, Host(areas, areas.Tree).Bounds.Width, Tolerance);
        }

        [AvaloniaFact]
        public void SplitArea_ALeaf_AddsAHostAndKeepsTheOtherHosts()
        {
            var areas = Show(0.3);
            var tree = Host(areas, areas.Tree);
            var inspector = Host(areas, areas.Inspector);
            var inspectorContent = inspector.Child;
            var tabs = Host(areas, areas.Tabs);

            var split = areas.Areas.SplitArea(areas.Inspector, SplitDirection.Horizontal);
            Settle();

            Assert.Same(tree, areas.Panel.HostOf(areas.Tree));
            Assert.Same(inspector, areas.Panel.HostOf(areas.Inspector));
            Assert.Same(inspectorContent, inspector.Child);
            Assert.Same(tabs, areas.Panel.HostOf(areas.Tabs));
            var added = Assert.IsType<Border>(areas.Panel.HostOf((AreaLeaf)split.Second));
            Assert.Equal(4, areas.Panel.GetVisualDescendants().OfType<Border>().Count(b => b.DataContext is AreaLeaf));
            Assert.NotNull(added.GetVisualRoot());
            Assert.NotNull(inspector.GetVisualRoot());
        }

        [AvaloniaFact]
        public void SplitArea_TheRoot_KeepsTheHostOfTheLeaf()
        {
            var leaf = new AreaLeaf("Tree");
            var tree = new AreaTree(leaf);
            var panel = new PanelAreas { Tree = tree };
            TestWindow.Show(panel, WindowWidth, WindowHeight);
            var host = panel.HostOf(leaf);

            tree.SplitArea(leaf, SplitDirection.Horizontal);
            Settle();

            Assert.Same(host, panel.HostOf(leaf));
            Assert.NotNull(host!.GetVisualRoot());
            Assert.Equal(panel.Bounds.Width / 2, host.Bounds.Width, Tolerance);
        }

        [AvaloniaFact]
        public void JoinArea_ASplit_RemovesAHostAndKeepsTheOther()
        {
            var areas = Show(0.3);
            var inspector = Host(areas, areas.Inspector);
            var tabs = Host(areas, areas.Tabs);
            var split = Assert.IsType<AreaSplit>(((AreaSplit)areas.Areas.Root).Second);

            areas.Areas.JoinArea(split, AreaSide.First);
            Settle();

            Assert.Null(areas.Panel.HostOf(areas.Tabs));
            Assert.Null(tabs.GetVisualRoot());
            Assert.Same(inspector, areas.Panel.HostOf(areas.Inspector));
            Assert.Equal(areas.Panel.Bounds.Height, inspector.Bounds.Height, Tolerance);
            Assert.Equal(2, areas.Panel.GetVisualDescendants().OfType<Border>().Count(b => b.DataContext is AreaLeaf));
        }

        [AvaloniaFact]
        public void JoinArea_TheRoot_ShowsTheKeptChild()
        {
            var areas = Show(0.3);
            var tree = Host(areas, areas.Tree);

            areas.Areas.JoinArea((AreaSplit)areas.Areas.Root, AreaSide.First);
            Settle();

            Assert.Same(tree, areas.Panel.Child);
            Assert.Null(areas.Panel.HostOf(areas.Inspector));
            Assert.Equal(areas.Panel.Bounds.Width, tree.Bounds.Width, Tolerance);
        }

        [AvaloniaFact]
        public void SwapAreas_ASplit_KeepsBothHostsAndExchangesTheirPlaces()
        {
            var areas = Show(0.3);
            var tree = Host(areas, areas.Tree);
            var split = (AreaSplit)areas.Areas.Root;
            var right = ((Grid)areas.Panel.Child!).Children.Single(c => c != tree);

            areas.Areas.SwapAreas(split);
            Settle();

            Assert.Same(tree, areas.Panel.HostOf(areas.Tree));
            Assert.Same(right, ((Grid)areas.Panel.Child!).Children.Single(c => c != tree));
            Assert.Equal(1, Grid.GetColumn(tree));
            Assert.Equal(0, Grid.GetColumn(right));
            Assert.Equal(areas.Panel.Bounds.Width * 0.3, tree.Bounds.Width, Tolerance);
            Assert.Equal(areas.Panel.Bounds.Width * 0.7, tree.Bounds.X, Tolerance);
        }

        [AvaloniaFact]
        public void Show_ASmallRatio_KeepsTheHostAtTheLeastSize()
        {
            var areas = Show(0.1);
            var least = Tokens.Get<double>(PanelAreas.AreaMinSizeKey);

            foreach (var leaf in new[] { areas.Tree, areas.Inspector, areas.Tabs })
            {
                var bounds = Host(areas, leaf).Bounds;
                Assert.True(bounds.Width >= least - Tolerance, $"{leaf.Key} is {bounds.Width} wide.");
                Assert.True(bounds.Height >= least - Tolerance, $"{leaf.Key} is {bounds.Height} high.");
            }
        }

        [AvaloniaFact]
        public void LeafTemplate_Set_BuildsTheContentOfEachLeaf()
        {
            var areas = new ThreeAreas(0.3);
            areas.Panel.LeafTemplate = new FuncDataTemplate<AreaLeaf>((leaf, _) => new TextBox { Text = leaf.Key });
            areas.Panel.Tree = areas.Areas;
            TestWindow.Show(areas.Panel, WindowWidth, WindowHeight);

            var content = Assert.IsType<TextBox>(Host(areas, areas.Inspector).Child);
            Assert.Equal("Inspector", content.Text);
            Assert.Same(areas.Inspector, content.DataContext);
        }

        [AvaloniaFact]
        public void LeafTemplate_Null_ShowsTheKey()
        {
            var areas = Show(0.3);

            var key = Assert.IsType<TextBlock>(Host(areas, areas.Tabs).Child);
            Assert.Equal("Tabs", key.Text);

            areas.Tabs.Key = "Layers";
            Settle();

            Assert.Equal("Layers", key.Text);
        }

        [AvaloniaFact]
        public void PointerEntered_AHost_SetsTheAreaUnderPointer()
        {
            var areas = new ThreeAreas(0.3);
            areas.Panel.LeafTemplate = new FuncDataTemplate<AreaLeaf>((leaf, _) => new Panel { Background = Brushes.Transparent });
            areas.Panel.Tree = areas.Areas;
            var window = TestWindow.Show(areas.Panel, WindowWidth, WindowHeight);
            TestWindow.Render();
            var inspector = Host(areas, areas.Inspector);
            var center = inspector.TranslatePoint(new Point(inspector.Bounds.Width / 2, inspector.Bounds.Height / 2), window)!.Value;

            window.MouseMove(center);
            Settle();

            Assert.Same(areas.Inspector, areas.Panel.AreaUnderPointer);
        }
    }
}
