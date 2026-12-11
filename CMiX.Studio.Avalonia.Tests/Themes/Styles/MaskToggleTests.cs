using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Parts;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Themes.Styles
{
    // The mask toggle is the icon toggle of the library with two icons of the Studio.
    // It looks like the other icon toggles: a dim icon while off, the action opacity while on, in the same color.
    public class MaskToggleTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private ToggleButton Show()
        {
            var toggle = new ToggleButton { Theme = (ControlTheme)Application.Current!.FindResource("ToggleButtonMask")! };
            windows.Add(new Window { Content = toggle, Width = 200, Height = 100 }).Show();
            Dispatcher.UIThread.RunJobs();
            return toggle;
        }

        private static Border Box(Control toggle) => toggle.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "border");

        private static AppIcon Icon(Control toggle) => toggle.GetVisualDescendants().OfType<AppIcon>().Single();

        private static Color BrushColor(string key) => ((ISolidColorBrush)Application.Current!.FindResource(key)!).Color;

        [AvaloniaFact]
        public void Show_TheToggleOffAndOn_ShowsTheOutlinedThenTheFilledIcon()
        {
            var toggle = Show();
            Assert.Equal("MaskOff", Icon(toggle).IconKey);

            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("Mask", Icon(toggle).IconKey);
        }

        [AvaloniaFact]
        public void Show_TheToggleOff_HasADimIcon()
        {
            var toggle = Show();

            Assert.Equal(0.6, Icon(toggle).Opacity);
            Assert.Equal(BrushColor("ForegroundBrush"), ((ISolidColorBrush)Icon(toggle).Foreground!).Color);
        }

        [AvaloniaFact]
        public void WhileOn_TheIconRestsAtTheActionOpacity_InTheSameColor()
        {
            var toggle = Show();

            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(0.9, Icon(toggle).Opacity);
            Assert.Equal(BrushColor("ForegroundBrush"), ((ISolidColorBrush)Icon(toggle).Foreground!).Color);
        }
    }
}
