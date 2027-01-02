using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Parts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using CompositionView = CMiX.Studio.Avalonia.Views.Composition;
using Layer = CMiX.Core.Compositing.Layer;
using Wave = CMiX.Core.Texturing.Filters.Wave;

namespace CMiX.Studio.Avalonia.Tests;

// Every scrolling panel shows the overlay bar of the tree and the lists. The bar lies in the gutter on the right of the content.
// The inspector has no gutter: its sections reach the sides. There the bar lies in the inset on the right of the cards.
public class ScrollBarLookTests : IDisposable
{
    public static TheoryData<string> Panels => ["Settings", "Entities"];

    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    // The panel in a window that is lower than its content, and the scroll viewer of the panel.
    private (Window Window, ScrollViewer Viewer) ShowPanel(string name)
    {
        var (_, mainWindow, viewModel) = windows.ShowMainWindow();
        viewModel.Project.CompositionManager.Edits.AddItem(typeof(Composition));
        var composition = (Composition)viewModel.Project.CompositionManager.SelectedItem;
        composition.LayerManager.Edits.AddItem(typeof(Layer));
        TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
        TestServiceProviderFactory.Pump();
        mainWindow.Close();

        UserControl panel = name switch
        {
            "Settings" => new TabSettings { DataContext = viewModel },
            "Entities" => new PanelMainTabs { DataContext = viewModel },
            _ => throw new ArgumentOutOfRangeException(nameof(name)),
        };

        var window = new Window { Content = panel, Width = 300, Height = 60 };
        window.Show();
        TestServiceProviderFactory.Pump();
        window.UpdateLayout();

        if (panel is PanelMainTabs)
            return (window, ViewerOfTheEntitiesTab(panel, window));
        return (window, ViewerOf(panel));
    }

    // The Entities tab of the main tabs is a TabRepository. Its content is its scroll viewer.
    private static ScrollViewer ViewerOfTheEntitiesTab(UserControl mainTabs, Window window)
    {
        var tabs = mainTabs.GetVisualDescendants().OfType<TabControl>().First();
        var tab = tabs.Items.OfType<TabItem>().Single(item => item.Header is AppIcon icon && icon.IconKey == "Geometry");
        tabs.SelectedItem = tab;
        TestServiceProviderFactory.Pump();
        window.UpdateLayout();
        return (ScrollViewer)tab.Content!;
    }

    private static ScrollViewer ViewerOf(UserControl panel) => (ScrollViewer)panel.Content!;

    public static TheoryData<string> TabViews => ["Composition", "LayerPostFX"];

    // A tab view does not scroll. The box that shows it scrolls. The scroll viewers of a template, as in a ListBox, do not count.
    [AvaloniaTheory]
    [MemberData(nameof(TabViews))]
    public void Show_TheTabViews_HaveNoScrollViewerOfTheirOwn(string name)
    {
        var provider = TestServiceProviderFactory.Create();
        var factory = provider.GetRequiredService<ControlFactory>();
        var layer = (Layer)factory.Create(typeof(Layer));
        UserControl view = name switch
        {
            "Composition" => new CompositionView { DataContext = factory.Create(typeof(Composition)) },
            "LayerPostFX" => new TabLayerPostFX { DataContext = layer },
            _ => throw new ArgumentOutOfRangeException(nameof(name)),
        };
        windows.Add(new Window { Content = view, Width = 400, Height = 800 }).Show();
        TestServiceProviderFactory.Pump();

        Assert.DoesNotContain(view.GetVisualDescendants().OfType<ScrollViewer>(), v => v.TemplatedParent is null);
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

        Assert.Same(Application.Current!.FindResource("ScrollViewerPanel"), viewer.Theme);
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

    // The inspector has the bar of the other panels. No card of a list goes below it.
    [AvaloniaFact]
    public void PanelInspector_ContentHigherThanTheView_ShowsItsBarBesideTheCards()
    {
        var screen = PanelInspectorScreen.Show(windows);
        for (var i = 0; i < 20; i++)
            screen.Layer.TextureModifierManager.Edits.AddItem(typeof(Wave));
        TestServiceProviderFactory.Pump();
        screen.Select(screen.LayerNode);
        var viewer = screen.Scroller;

        var bar = viewer.GetVisualDescendants().OfType<ScrollBar>()
            .First(b => b.TemplatedParent == viewer && b.Orientation == Orientation.Vertical);

        Assert.Same(Application.Current!.FindResource("ScrollViewerPanel"), viewer.Theme);
        Assert.True(viewer.Extent.Height > viewer.Viewport.Height, "The content is not higher than the view, so the test proves nothing.");
        Assert.True(bar.IsVisible, "The bar is not shown.");
        Assert.True(bar.Bounds.Width > 0);
        var barLeft = bar.TranslatePoint(new Point(0, 0), viewer)!.Value.X;
        var cards = screen.Editor.GetVisualDescendants().OfType<Card>().Where(card => card.IsEffectivelyVisible).ToList();
        Assert.NotEmpty(cards);
        var right = cards.Max(card => card.TranslatePoint(new Point(card.Bounds.Width, 0), viewer)!.Value.X);
        Assert.True(barLeft >= right - 0.5, $"The bar is over a card: the bar starts at {barLeft}, the card ends at {right}.");
        Assert.True(barLeft + bar.Bounds.Width <= viewer.Bounds.Width + 0.5, "The bar is outside the scroll viewer.");
    }
}
