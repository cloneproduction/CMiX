// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Preview;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.UI.Entries;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Preview;

// ToolbarPreview: the bar shows only for the choice Preview, its data is the panel around it, and its buttons change the zoom of that panel.
public class ToolbarPreviewTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private static ToolbarPreview[] BarsOf(PanelSide panel) => panel.GetVisualDescendants().OfType<ToolbarPreview>().ToArray();

    [AvaloniaFact]
    public void Choice_FromPreviewToTreeAndBack_GivesTheBarOnlyThePanel()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        var panel = TestServiceProviderFactory.PanelSideAt(window, PanelSidePosition.Left);
        var otherData = new List<object>();

        void OnDataContextChanged(AvaloniaPropertyChangedEventArgs change)
        {
            if (change.Sender is ToolbarPreview && change.NewValue is { } data and not PanelSide)
                otherData.Add(data);
        }

        using var subscription = StyledElement.DataContextProperty.Changed.Subscribe(new DataContextObserver(OnDataContextChanged));

        TestServiceProviderFactory.ShowChoice(viewModel, PanelChoice.Preview, PanelSidePosition.Left);
        Assert.Same(panel, Assert.Single(BarsOf(panel)).DataContext);

        TestServiceProviderFactory.ShowChoice(viewModel, PanelChoice.Tree, PanelSidePosition.Left);
        Assert.Empty(BarsOf(panel));

        TestServiceProviderFactory.ShowChoice(viewModel, PanelChoice.Preview, PanelSidePosition.Left);
        var bar = Assert.Single(BarsOf(panel));
        Assert.Same(panel, bar.DataContext);
        var header = bar.GetVisualDescendants().OfType<EntryContent>().Single(entry => entry.Name == "headerContent");
        Assert.Same(viewModel.PreviewSelection, header.DataContext);
        Assert.Empty(otherData);
    }

    private static readonly Size Panel = new(400, 300);
    private static readonly PixelSize Image = new(1000, 500);

    // The bar alone. No PanelPreview updates the zoom, so the test gives the image.
    private (Window Window, ToolbarPreview Bar, PreviewZoom Zoom) ShowBar()
    {
        var side = new PanelSide();
        var bar = new ToolbarPreview { DataContext = side, VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top };
        var window = windows.Add(new Window { Content = bar, Width = 442, Height = 400 });
        window.Show();
        window.Settle();
        return (window, bar, side.PreviewViewSettings.Zoom);
    }

    private (Window Window, ToolbarPreview Bar, PreviewZoom Zoom) ShowBarWithImage()
    {
        var shown = ShowBar();
        shown.Zoom.Update(Panel, Image, 1);
        shown.Window.Settle();
        return shown;
    }

    private static T Part<T>(Control root, string name) where T : Control =>
        root.GetVisualDescendants().OfType<T>().Single(part => part.Name == name);

    private static bool IsFitOn(ToolbarPreview bar) => Part<ToggleButton>(bar, "fitToggle").IsChecked == true;

    private static string? PercentOf(ToolbarPreview bar) => Part<TextBlock>(bar, "zoomText").Text;

    private static void ClickFit(Window window, ToolbarPreview bar) =>
        PopupMouse.Click(window, Part<ToggleButton>(bar, "fitToggle"), MouseButton.Left);

    private static List<MenuItem> OpenMenu(Window window, ToolbarPreview bar)
    {
        PopupMouse.Click(window, Part<Button>(bar, "zoomButton"), MouseButton.Left);
        return window.GetVisualDescendants().OfType<MenuFlyoutPresenter>().Single().GetVisualDescendants().OfType<MenuItem>().ToList();
    }

    private static void Pick(Window window, ToolbarPreview bar, string header)
    {
        PopupMouse.ClickEntry(OpenMenu(window, bar).Single(entry => (string?)entry.Header == header));
        Assert.False(Part<Button>(bar, "zoomButton").Flyout!.IsOpen);
    }

    [AvaloniaFact]
    public void Fit_InEachMode_IsOnOnlyInFit()
    {
        var (window, bar, zoom) = ShowBarWithImage();
        var previewToggle = Part<RadioButton>(bar, "previewToggle");
        previewToggle.IsChecked = true;
        Assert.True(IsFitOn(bar));

        for (var round = 0; round < 2; round++)
        {
            zoom.ZoomAt(new Point(200, 150), 1.15);
            Assert.False(IsFitOn(bar));
            ClickFit(window, bar);
            Assert.Equal(PreviewZoomMode.Fit, zoom.Mode);
            Assert.True(IsFitOn(bar));

            zoom.Fill();
            Assert.False(IsFitOn(bar));
            zoom.Fit();
            Assert.True(IsFitOn(bar));
        }

        Assert.True(previewToggle.IsChecked);
    }

    [AvaloniaFact]
    public void Fit_ClickedTwoTimesInFit_StaysOn()
    {
        var (window, bar, zoom) = ShowBarWithImage();

        for (var click = 0; click < 2; click++)
        {
            ClickFit(window, bar);
            Assert.True(IsFitOn(bar));
            Assert.Equal(PreviewZoomMode.Fit, zoom.Mode);
        }
    }

    [AvaloniaFact]
    public void Menu_EachEntry_GivesItsModeOrItsScale()
    {
        var (window, bar, zoom) = ShowBarWithImage();
        Assert.Equal(["Fit", "Fill", "25%", "50%", "100%", "200%", "400%"], OpenMenu(window, bar).Select(entry => entry.Header));
        Part<Button>(bar, "zoomButton").Flyout!.Hide();
        window.Settle();

        foreach (var (header, mode, scale) in new[]
        {
            ("Fill", PreviewZoomMode.Fill, 0.6),
            ("Fit", PreviewZoomMode.Fit, 0.4),
            ("25%", PreviewZoomMode.Free, 0.25),
            ("50%", PreviewZoomMode.Free, 0.5),
            ("100%", PreviewZoomMode.Free, 1),
            ("200%", PreviewZoomMode.Free, 2),
            ("400%", PreviewZoomMode.Free, 4),
        })
        {
            Pick(window, bar, header);

            Assert.Equal(mode, zoom.Mode);
            Assert.Equal(scale, zoom.Scale, 1e-9);
            Assert.Equal(mode == PreviewZoomMode.Fit, IsFitOn(bar));
        }
    }

    [AvaloniaFact]
    public void Menu_EachEntry_ShowsItsShortcutOfNow()
    {
        var (_, window, viewModel) = windows.ShowMainWindow();
        TestServiceProviderFactory.ShowChoice(viewModel, PanelChoice.Preview, PanelSidePosition.Left);
        window.Settle();
        var bar = Assert.Single(BarsOf(TestServiceProviderFactory.PanelSideAt(window, PanelSidePosition.Left)));
        string[] names = ["Fit", "Fill", "Zoom25", "Zoom50", "Zoom100", "Zoom200", "Zoom400"];

        var entries = OpenMenu(window, bar);
        Assert.Equal(names.Select(name => viewModel.Shortcuts["Preview." + name]), entries.Select(entry => entry.InputGesture));
        Assert.All(entries, entry => Assert.NotNull(entry.InputGesture));

        var gesture = new KeyGesture(Key.J, KeyModifiers.Control);
        viewModel.Shortcuts.Set("Preview.Fit", gesture);
        Assert.Equal(gesture, entries[0].InputGesture);
    }

    [AvaloniaFact]
    public void Percent_AfterEachZoom_IsTheScaleInWholeNumbers()
    {
        var (_, bar, zoom) = ShowBarWithImage();
        Assert.Equal("40%", PercentOf(bar));

        zoom.ZoomAt(new Point(200, 150), 1.15);
        Assert.Equal("46%", PercentOf(bar));

        zoom.SetScale(16);
        Assert.Equal("1600%", PercentOf(bar));

        zoom.Update(Panel, default, 1);
        Assert.Equal("", PercentOf(bar));

        zoom.Update(Panel, Image, 1);
        Assert.Equal("1600%", PercentOf(bar));
    }

    [AvaloniaFact]
    public void Buttons_WithNoImage_ChangeNothing()
    {
        var (window, bar, zoom) = ShowBar();

        for (var round = 0; round < 2; round++)
        {
            ClickFit(window, bar);
            Pick(window, bar, "Fill");
            Pick(window, bar, "200%");
            Assert.True(IsFitOn(bar));
            Assert.Equal(PreviewZoomMode.Fit, zoom.Mode);
            Assert.Equal("", PercentOf(bar));
        }

        zoom.Update(Panel, Image, 1);
        zoom.Fill();
        zoom.Update(Panel, default, 1);
        for (var click = 0; click < 2; click++)
        {
            ClickFit(window, bar);
            Assert.False(IsFitOn(bar));
            Assert.Equal(PreviewZoomMode.Fill, zoom.Mode);
        }

        zoom.Update(Panel, Image, 1);
        ClickFit(window, bar);
        Assert.True(IsFitOn(bar));
    }

    [AvaloniaFact]
    public void Bar_InTheDefaultWidth_KeepsThePinAndTheZoomButtonsWhole()
    {
        var screen = TreeMainScreen.Show(windows, layers: 1);
        screen.Layer(0).Name.Value = "A long name of a layer in the project";
        screen.Tree.Selection.SelectedNode = screen.LayerNode(0);
        var side = new PanelSide { Context = screen.ViewModel, Choice = PanelChoice.Preview };
        var window = windows.Add(new Window { Content = side, Width = 442, Height = 300 });
        window.Show();
        window.Settle();
        var bar = Part<Border>(side, "bar");

        Rect PlaceOf(Control part) => new(part.TranslatePoint(default, bar)!.Value, part.Bounds.Size);

        var header = Part<EntryContent>(side, "headerContent");
        var fit = Part<ToggleButton>(side, "fitToggle");
        var zoomButton = Part<Button>(side, "zoomButton");
        var pin = PlaceOf(Part<ToggleButton>(side, "pinToggle"));
        Assert.Equal(442, side.Bounds.Width);
        Assert.True(header.IsVisible);
        Assert.Equal("A long name of a layer in the project", header.Text);
        Assert.Equal(new Size(16, 16), pin.Size);
        Assert.True(PlaceOf(header).Contains(pin), $"The pin {pin} is cut by the name {PlaceOf(header)}.");
        Assert.True(PlaceOf(Part<ListBox>(side, "outputNumbers")).Right <= PlaceOf(header).Left);
        AssertZoomButtonsAreWhole();
        Assert.True(pin.Right <= PlaceOf(fit).Left);

        side.Source = screen.ViewModel.PreviewSources.Outputs.First(output => output.IsUsed).Text;
        window.Settle();
        Assert.False(header.IsVisible);
        AssertZoomButtonsAreWhole();

        void AssertZoomButtonsAreWhole()
        {
            var inside = new Rect(bar.Bounds.Size).Deflate(bar.Padding);
            Assert.Equal(new Size(24, 24), fit.Bounds.Size);
            Assert.Equal(new Size(64, 24), zoomButton.Bounds.Size);
            Assert.Equal(4, PlaceOf(zoomButton).Left - PlaceOf(fit).Right);
            Assert.Equal(inside.Right, PlaceOf(zoomButton).Right);
            Assert.True(inside.Contains(PlaceOf(fit)));
        }
    }

    private sealed class DataContextObserver(Action<AvaloniaPropertyChangedEventArgs> onNext) : IObserver<AvaloniaPropertyChangedEventArgs>
    {
        public void OnCompleted()
        {
        }

        public void OnError(Exception error)
        {
        }

        public void OnNext(AvaloniaPropertyChangedEventArgs value) => onNext(value);
    }
}
