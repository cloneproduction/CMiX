using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Panels;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing
{
    // The settings of a texture sit directly in the view. Only the Filter section is an expander,
    // and its background is transparent, so it shows the color of the parent.
    public class TextureViewTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private Texture Show()
        {
            var view = new Texture();
            windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
            Dispatcher.UIThread.RunJobs();
            return view;
        }

        [AvaloniaFact]
        public void Show_TheView_HasOnlyTheFilterExpander()
        {
            var expander = Assert.Single(Show().GetVisualDescendants().OfType<ExpanderIndented>());

            Assert.Equal("Filter", expander.Header);
        }

        [AvaloniaFact]
        public void Show_InABody_TheSettingsStartPaddingSectionInAndTheFilterReachesTheEdges()
        {
            var view = new Texture();
            var padding = (Thickness)Application.Current!.FindResource("PaddingSection")!;
            var body = new PanelSectionBody { Padding = padding, Content = view };
            windows.Add(new Window { Content = body, Width = 400, Height = 600 }).Show();
            Dispatcher.UIThread.RunJobs();

            var settings = view.GetVisualDescendants().OfType<ContentControl>().First();
            var filter = (Control)view.GetVisualDescendants().OfType<ExpanderIndented>().Single().GetVisualChildren().Single();

            Assert.Equal(new Point(padding.Left, padding.Top), settings.TranslatePoint(new Point(0, 0), body));
            Assert.Equal(0, filter.TranslatePoint(new Point(0, 0), body)!.Value.X);
            Assert.Equal(body.Bounds.Width, filter.Bounds.Width);
        }

        [AvaloniaFact]
        public void Show_TheFilterExpander_HasATransparentBackground()
        {
            var expander = Show().GetVisualDescendants().OfType<ExpanderIndented>().Single();

            var brush = Assert.IsAssignableFrom<ISolidColorBrush>(expander.Background);
            Assert.Equal(Colors.Transparent, brush.Color);
        }
    }
}
