using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Areas;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Controls.Layer;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using CompositionView = CMiX.Studio.Avalonia.Views.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests
{
    // Every scrolling panel but the inspector shows the overlay bar of the tree and the lists. The bar lies in the gutter on the right of the content.
    public class ScrollBarLookTests : IDisposable
    {
        public static TheoryData<string> Panels => new() { "Settings", "Entities", "Composition", "LayerPostFX", "LayerLight" };

        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        // The panel in a window that is lower than its content, and the scroll viewer of the panel.
        private (Window Window, ScrollViewer Viewer) ShowPanel(string name)
        {
            var (_, mainWindow, viewModel) = windows.ShowMainWindow();
            viewModel.Project.CompositionManager.AddItem(typeof(Composition));
            var composition = (Composition)viewModel.Project.CompositionManager.SelectedItem;
            composition.LayerManager.AddItem(typeof(Layer));
            var layer = (Layer)composition.LayerManager.SelectedItem;
            TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
            TestServiceProviderFactory.Pump();
            mainWindow.Close();

            UserControl panel = name switch
            {
                "Inspector" => new PanelInspector { DataContext = viewModel.ProjectTree },
                "Settings" => new TabSettings { DataContext = viewModel },
                "Entities" => new TabEntities { DataContext = viewModel },
                "Composition" => new TabComposition { DataContext = viewModel },
                "LayerPostFX" or "LayerLight" => new Views.Layer { DataContext = layer },
                _ => throw new ArgumentOutOfRangeException(nameof(name)),
            };
            if (panel is PanelInspector)
                viewModel.ProjectTree.Inspect(viewModel.ProjectTree.CompositionNodes()[0].Children[0].Children[0]);

            var window = new Window { Content = panel, Width = 300, Height = 60 };
            window.Show();
            TestServiceProviderFactory.Pump();
            if (panel is Views.Layer)
            {
                panel.GetVisualDescendants().OfType<TabControl>().First().SelectedIndex = name == "LayerPostFX" ? 3 : 2;
                TestServiceProviderFactory.Pump();
            }
            window.UpdateLayout();

            return (window, ViewerOf(panel));
        }

        private static ScrollViewer ViewerOf(UserControl panel)
        {
            if (panel is PanelInspector inspector)
                return inspector.FindControl<ScrollViewer>("scroller")!;
            if (panel is TabComposition)
                return panel.GetVisualDescendants().OfType<CompositionView>().Single().FindAncestorOfType<ScrollViewer>()!;
            if (panel is Views.Layer)
            {
                var tabControl = panel.GetVisualDescendants().OfType<TabControl>().First();
                return tabControl.GetVisualDescendants().OfType<ScrollViewer>().First(v => v.TemplatedParent == tabControl);
            }
            return (ScrollViewer)panel.Content!;
        }

        public static TheoryData<string> TabViews => new() { "Composition", "LayerEntity", "LayerCamera", "LayerLight", "LayerPostFX" };

        // A tab view does not scroll. The box that shows it scrolls. The scroll viewers of a template, as in a ListBox, do not count.
        [AvaloniaTheory]
        [MemberData(nameof(TabViews))]
        public void Show_TheFiveTabViews_HaveNoScrollViewerOfTheirOwn(string name)
        {
            var provider = TestServiceProviderFactory.Create();
            var factory = provider.GetRequiredService<ControlFactory>();
            var layer = (Layer)factory.Create(typeof(Layer));
            UserControl view = name switch
            {
                "Composition" => new CompositionView { DataContext = factory.Create(typeof(Composition)) },
                "LayerEntity" => new TabLayerEntity { DataContext = layer },
                "LayerCamera" => new TabLayerCamera { DataContext = layer },
                "LayerLight" => new TabLayerLight { DataContext = layer },
                "LayerPostFX" => new TabLayerPostFX { DataContext = layer },
                _ => throw new ArgumentOutOfRangeException(nameof(name)),
            };
            windows.Add(new Window { Content = view, Width = 400, Height = 800 }).Show();
            TestServiceProviderFactory.Pump();

            Assert.DoesNotContain(view.GetVisualDescendants().OfType<ScrollViewer>(), v => v.TemplatedParent == null);
        }

        [AvaloniaTheory]
        [MemberData(nameof(Panels))]
        public void Panel_ContentHigherThanTheView_ShowsTheOverlayBarInTheGutter(string name)
        {
            var (window, viewer) = ShowPanel(name);

            var bar = viewer.GetVisualDescendants().OfType<ScrollBar>()
                .First(b => b.TemplatedParent == viewer && b.Orientation == Orientation.Vertical);
            var presenter = viewer.GetVisualDescendants().OfType<ScrollContentPresenter>().First(p => p.TemplatedParent == viewer);
            var gutter = Assert.IsType<Thickness>(Application.Current!.FindResource("ScrollBarGutter"));
            var barBox = new Rect(bar.TranslatePoint(new Point(0, 0), window)!.Value, bar.Bounds.Size);
            var presenterBox = new Rect(presenter.TranslatePoint(new Point(0, 0), window)!.Value, presenter.Bounds.Size);
            var viewerBox = new Rect(viewer.TranslatePoint(new Point(0, 0), window)!.Value, viewer.Bounds.Size);

            Assert.Same(Application.Current!.FindResource("ScrollViewerOverlayKeepOffset"), viewer.Theme);
            Assert.Same(Application.Current!.FindResource("ScrollViewerOverlay"), viewer.Theme.BasedOn);
            Assert.True(viewer.Extent.Height > viewer.Viewport.Height, "The content is not higher than the view, so the test proves nothing.");
            Assert.True(bar.IsVisible, "The bar is not shown.");
            Assert.True(bar.Bounds.Width > 0);
            Assert.Equal(viewerBox.Width - 2 * gutter.Right, presenterBox.Width, 1);
            Assert.Equal(gutter.Right, presenterBox.Left - viewerBox.Left, 1);
            Assert.True(barBox.Left >= presenterBox.Right - 0.5, "The bar is over the content.");
            Assert.True(barBox.Right <= viewerBox.Right + 0.5, "The bar is outside the scroll viewer.");
            window.Close();
        }

        [AvaloniaTheory]
        [MemberData(nameof(Panels))]
        public void Scroll_APanelToTheEnd_ShowsTheEndOfTheContent(string name)
        {
            var (window, viewer) = ShowPanel(name);
            var presenter = viewer.GetVisualDescendants().OfType<ScrollContentPresenter>().First(p => p.TemplatedParent == viewer);
            var content = presenter.Child!;
            var margin = Assert.IsType<Thickness>(Application.Current!.FindResource("PaddingPanel"));

            Assert.Equal(new Point(margin.Left, margin.Top), presenter.TranslatePoint(new Point(0, 0), viewer)!.Value);

            viewer.Offset = new Vector(0, viewer.Extent.Height);
            TestServiceProviderFactory.Pump();
            window.UpdateLayout();

            var bottom = content.TranslatePoint(new Point(0, content.Bounds.Height), presenter)!.Value.Y;
            Assert.Equal(presenter.Bounds.Height, bottom, 1);
            window.Close();
        }

        // The inspector scrolls with the wheel. It shows no bar and keeps no gutter.
        [AvaloniaFact]
        public void PanelInspector_ContentHigherThanTheView_ShowsNoBarAndNoGutter()
        {
            var (window, viewer) = ShowPanel("Inspector");

            var bar = viewer.GetVisualDescendants().OfType<ScrollBar>()
                .First(b => b.TemplatedParent == viewer && b.Orientation == Orientation.Vertical);
            var presenter = viewer.GetVisualDescendants().OfType<ScrollContentPresenter>().First(p => p.TemplatedParent == viewer);

            Assert.Same(Application.Current!.FindResource("ScrollViewerOverlayKeepOffset"), viewer.Theme);
            Assert.True(viewer.Extent.Height > viewer.Viewport.Height, "The content is not higher than the view, so the test proves nothing.");
            Assert.False(bar.IsVisible, "The bar is shown.");
            Assert.Equal(viewer.Bounds.Width, presenter.Bounds.Width, 1);
            window.Close();
        }
    }
}
