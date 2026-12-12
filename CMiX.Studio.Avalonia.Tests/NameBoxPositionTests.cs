using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Texts;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;

namespace CMiX.Studio.Avalonia.Tests
{
    // The text of a name is at the same place when it is shown and when it is edited. Every name of the app is a
    // TextBoxEditable: the entries of the tree and of the lists use the same control.
    public class NameBoxPositionTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private sealed class Measure
        {
            public Rect DisplayBox { get; init; }
            public Point DisplayText { get; init; }
            public Rect InputBox { get; init; }
            public Point EditText { get; init; }
            public Vector Scroll { get; init; }
            public ScrollBarVisibility VerticalScroll { get; init; }
        }

        // The boxes and the origin of the text in the display mode and in the edit mode, in window coordinates.
        private static Measure Take(Window window, TextBoxEditable box)
        {
            var display = box.GetVisualDescendants().OfType<TextBlock>().First(block => block.Name == "textDisplay");
            var displayBorder = box.GetVisualDescendants().OfType<Border>().First(border => border.Name == "textDisplayBorder");
            var input = box.GetVisualDescendants().OfType<TextBox>().First();

            window.UpdateLayout();
            var displayBox = new Rect(displayBorder.TranslatePoint(new Point(0, 0), window)!.Value, displayBorder.Bounds.Size);
            var displayText = display.TranslatePoint(new Point(display.Padding.Left, display.Padding.Top), window)!.Value;

            box.IsEditing = true;
            TestServiceProviderFactory.Pump();
            window.UpdateLayout();
            var presenter = input.GetVisualDescendants().OfType<TextPresenter>().First(p => p.Name == "PART_TextPresenter");
            var viewer = input.GetVisualDescendants().OfType<ScrollViewer>().First();
            return new Measure
            {
                DisplayBox = displayBox,
                DisplayText = displayText,
                InputBox = new Rect(input.TranslatePoint(new Point(0, 0), window)!.Value, input.Bounds.Size),
                EditText = presenter.TranslatePoint(new Point(0, 0), window)!.Value,
                Scroll = viewer.Offset,
                VerticalScroll = ScrollViewer.GetVerticalScrollBarVisibility(input)
            };
        }

        private static void AssertSamePlace(Measure measure)
        {
            // The text is at the same place.
            Assert.Equal(measure.DisplayText, measure.EditText);

            // The two boxes have the same height and the same top, so any rounding is the same for both.
            Assert.Equal(measure.DisplayBox.Top, measure.InputBox.Top);
            Assert.Equal(measure.DisplayBox.Height, measure.InputBox.Height);

            // The edit mode does not scroll the text.
            Assert.Equal(0, measure.Scroll.Y);
            Assert.Equal(ScrollBarVisibility.Disabled, measure.VerticalScroll);
        }

        [AvaloniaFact]
        public void Show_ANameBox_PutsTheTextAtTheSamePlaceInBothModes()
        {
            var box = new TextBoxEditable { Text = "Layer.001" };
            var window = windows.Add(new Window { Content = box, Width = 300, Height = 100 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            AssertSamePlace(Take(window, box));
        }

        // A font size with a fractional line height is where a rounding of 1 pixel shows.
        [AvaloniaFact]
        public void Show_ANameBoxOfAnyHeightAndFontSize_PutsTheTextAtTheSamePlaceInBothModes()
        {
            foreach (var (height, fontSize) in new[] { (20.0, 12.0), (21.0, 12.5), (24.0, 12.5), (24.0, 13.3), (25.0, 11.7), (31.0, 12.5), (24.0, 10.0) })
            {
                var box = new TextBoxEditable { Text = "Layer.001", Height = height, FontSize = fontSize };
                var window = new Window { Content = box, Width = 300, Height = 100 };
                window.Show();
                Dispatcher.UIThread.RunJobs();

                AssertSamePlace(Take(window, box));
                window.Close();
            }
        }

        // A window with the display scale of a monitor. The layout rounds every box to the pixels of that scale.
        private static Window ScaledWindow(Control content, double scale)
        {
            var window = new Window { Content = content, Width = 300, Height = 100 };
            var field = window.PlatformImpl!.GetType().GetField("<RenderScaling>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!;
            field.SetValue(window.PlatformImpl, scale);
            var changed = (Action<double>?)window.PlatformImpl.GetType().GetProperty("ScalingChanged")!.GetValue(window.PlatformImpl);
            changed?.Invoke(scale);
            return window;
        }

        // The origin of the text line in the pixels of the monitor, in the display mode and then in the edit mode.
        private sealed record TextOrigins(Point Shown, Point Edited);

        private static TextOrigins TextOriginsInPixels(double scale)
        {
            var entry = new EntryIcon { Icon = "Camera", Title = "Camera.001" };
            var window = ScaledWindow(new ListBoxCMiX { ItemsSource = new[] { entry } }, scale);
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var box = entry.GetVisualDescendants().OfType<TextBoxEditable>().Single();
            var display = box.GetVisualDescendants().OfType<TextBlock>().First(block => block.Name == "textDisplay");
            var shown = display.TranslatePoint(new Point(display.Padding.Left, display.Padding.Top), window)!.Value * scale;

            box.IsEditing = true;
            TestServiceProviderFactory.Pump();
            window.UpdateLayout();
            var presenter = box.GetVisualDescendants().OfType<TextPresenter>().First(part => part.Name == "PART_TextPresenter");
            var edited = presenter.TranslatePoint(default, window)!.Value * scale;
            window.Close();
            return new TextOrigins(shown, edited);
        }

        // The Studio runs at a display scale of 175% on a 4K monitor. The text line starts on the same pixel in both modes.
        [AvaloniaFact]
        public void Edit_ANameInAListAtAnyDisplayScale_KeepsTheTextOnTheSamePixel()
        {
            foreach (var scale in new[] { 1.0, 1.25, 1.5, 1.75, 2.0 })
            {
                var origins = TextOriginsInPixels(scale);

                Assert.True(Math.Abs(origins.Shown.X - origins.Edited.X) < 0.01 && Math.Abs(origins.Shown.Y - origins.Edited.Y) < 0.01, $"At {scale}: {origins}.");
            }
        }

        [AvaloniaFact]
        public void Show_ANameInTheTree_PutsTheTextAtTheSamePlaceInBothModes()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            viewModel.Project.CompositionManager.AddItem(typeof(Composition));
            TestServiceProviderFactory.Pump();
            Support.TreeTestScreen.Settle(window);
            var tree = window.GetVisualDescendants().OfType<PanelProjectTree>().Single();
            var box = tree.Entries.GetVisualDescendants().OfType<TextBoxEditable>().First(name => name.IsEffectivelyVisible && !name.IsReadOnly);

            AssertSamePlace(Take(window, box));
        }

        [AvaloniaFact]
        public void Show_ANameInTheList_PutsTheTextAtTheSamePlaceInBothModes()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            viewModel.Project.CompositionManager.AddItem(typeof(Composition));
            TestServiceProviderFactory.SelectMainTab(window, "Composition");
            TestServiceProviderFactory.Pump();
            var tree = window.GetVisualDescendants().OfType<PanelProjectTree>().Single();
            var box = window.GetVisualDescendants().OfType<EntryComposable>().First()
                .GetVisualDescendants().OfType<TextBoxEditable>().First();
            Assert.False(tree.IsVisualAncestorOf(box));

            AssertSamePlace(Take(window, box));
        }
    }
}
