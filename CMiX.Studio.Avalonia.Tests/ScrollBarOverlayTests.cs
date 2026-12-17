using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Tree;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests
{
    // The scroll bar of a list or of the tree lies in a room on the right of the content. The content has the same width with a bar and without one.
    public class ScrollBarOverlayTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static ScrollBar VerticalBarOf(Control control) =>
            control.GetVisualDescendants().OfType<ScrollBar>().First(bar => bar.Orientation == global::Avalonia.Layout.Orientation.Vertical);

        // The width of the first entry of a list with the number of entries. Many entries need a bar, few entries do not.
        private static (double Width, bool BarShown) FirstEntryOfAList(int count)
        {
            var list = new ListBox { Width = 200, Height = 96 };
            for (var i = 0; i < count; i++)
                list.Items.Add(new Border { Height = 24, Tag = "entry" });
            var window = new Window { Content = list, Width = 300, Height = 200 };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var entry = list.GetVisualDescendants().OfType<ListBoxItem>().First();
            var width = entry.Bounds.Width;
            var shown = VerticalBarOf(list).IsVisible;
            window.Close();
            return (width, shown);
        }

        [AvaloniaFact]
        public void Show_AListWithManyEntries_ShowsTheBarAndKeepsTheEntryWidth()
        {
            var few = FirstEntryOfAList(2);
            var many = FirstEntryOfAList(20);

            Assert.False(few.BarShown);
            Assert.True(many.BarShown);
            Assert.Equal(few.Width, many.Width);
        }

        [AvaloniaFact]
        public void Show_TheBarOfAList_LiesInTheRoomOnTheRight()
        {
            var list = new ListBox { Width = 200, Height = 96 };
            for (var i = 0; i < 20; i++)
                list.Items.Add(new Border { Height = 24 });
            var window = new Window { Content = list, Width = 300, Height = 200 };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var bar = VerticalBarOf(list);
            var entry = list.GetVisualDescendants().OfType<ListBoxItem>().First();
            var viewer = list.GetVisualDescendants().OfType<ScrollViewer>().First();
            var barBox = new Rect(bar.TranslatePoint(new Point(0, 0), window)!.Value, bar.Bounds.Size);
            var entryBox = new Rect(entry.TranslatePoint(new Point(0, 0), window)!.Value, entry.Bounds.Size);
            var viewerBox = new Rect(viewer.TranslatePoint(new Point(0, 0), window)!.Value, viewer.Bounds.Size);

            Assert.True(bar.IsVisible);
            Assert.True(bar.Bounds.Width > 0);
            Assert.True(barBox.Left >= entryBox.Right - 0.5, "The bar is over the entries.");
            Assert.True(barBox.Right <= viewerBox.Right + 0.5, "The bar is outside the scroll viewer.");
            window.Close();
        }

        // The bar keeps the space of ScrollBarMargin from the top and the bottom of the list, so it does not touch the outline.
        [AvaloniaFact]
        public void Show_TheBarOfAList_KeepsItsMarginFromTheTopAndTheBottom()
        {
            var list = new ListBox { Width = 200, Height = 96 };
            for (var i = 0; i < 20; i++)
                list.Items.Add(new Border { Height = 24 });
            var window = new Window { Content = list, Width = 300, Height = 200 };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var bar = VerticalBarOf(list);
            var viewer = list.GetVisualDescendants().OfType<ScrollViewer>().First();
            var margin = Assert.IsType<Thickness>(Application.Current!.FindResource("ScrollBarMargin"));
            var barTop = bar.TranslatePoint(new Point(0, 0), viewer)!.Value.Y;
            var barBottom = barTop + bar.Bounds.Height;

            Assert.True(margin.Top > 0);
            Assert.Equal(margin.Top, barTop, 1);
            Assert.Equal(viewer.Bounds.Height - margin.Bottom, barBottom, 1);
            window.Close();
        }

        // The room on the right of the content is the width of the bar and of its margins. If one of them changes, the other must too.
        [AvaloniaFact]
        public void Show_TheRoomOnTheRight_IsTheWidthOfTheBarAndItsMargins()
        {
            var list = new ListBox { Width = 200, Height = 96 };
            for (var i = 0; i < 20; i++)
                list.Items.Add(new Border { Height = 24 });
            var window = new Window { Content = list, Width = 300, Height = 200 };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var bar = VerticalBarOf(list);
            var gutter = Assert.IsType<Thickness>(Application.Current!.FindResource("ScrollBarGutter"));

            Assert.Equal(gutter.Right, bar.Width + bar.Margin.Left + bar.Margin.Right);
            Assert.Equal(0, gutter.Left + gutter.Top + gutter.Bottom);
            window.Close();
        }

        [AvaloniaFact]
        public void Show_TheThumbOfTheBar_UsesTheWidgetOutlineGrey()
        {
            var list = new ListBox { Width = 200, Height = 96 };
            for (var i = 0; i < 20; i++)
                list.Items.Add(new Border { Height = 24 });
            var window = new Window { Content = list, Width = 300, Height = 200 };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var thumb = list.GetVisualDescendants().OfType<Thumb>().First(t => t.Name == "thumb");
            var idle = Assert.IsAssignableFrom<global::Avalonia.Media.ISolidColorBrush>(thumb.Background).Color;
            var outline = Assert.IsAssignableFrom<global::Avalonia.Media.ISolidColorBrush>(Application.Current!.FindResource("OutlineWidgetBrush")).Color;

            Assert.Equal(outline, idle);
            window.Close();
        }

        // The tree with a composition and the number of layers: many layers need a bar.
        private (double EntryWidth, bool BarShown) FirstEntryOfTheTree(int layers)
        {
            var (provider, window, viewModel) = windows.ShowMainWindow();
            viewModel.Project.CompositionManager.AddItem(typeof(Composition));
            var composition = (Composition)viewModel.Project.CompositionManager.SelectedItem;
            for (var i = 0; i < layers; i++)
                composition.LayerManager.AddItem(typeof(Layer));
            TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
            TestServiceProviderFactory.Pump();
            Support.TreeTestScreen.Settle(window);

            var tree = window.GetVisualDescendants().OfType<PanelProjectTree>().Single();
            var entry = tree.Entries.RealizedEntries.First();
            var result = (entry.Bounds.Width, VerticalBarOf(tree.Scroller).IsVisible);
            window.Close();
            return result;
        }

        [AvaloniaFact]
        public void Show_ATreeWithManyEntries_ShowsTheBarAndKeepsTheEntryWidth()
        {
            var few = FirstEntryOfTheTree(1);
            var many = FirstEntryOfTheTree(60);

            Assert.False(few.BarShown);
            Assert.True(many.BarShown);
            Assert.Equal(few.EntryWidth, many.EntryWidth);
        }
    }
}
